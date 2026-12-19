using System.Security.Claims;
using System.Text;
using LabSphere.Application.Interfaces;
using LabSphere.Domain.Entities;
using LabSphere.Domain.Enums;
using LabSphere.Infrastructure.Data;
using LabSphere.Infrastructure.Identity;
using LabSphere.Web.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

namespace LabSphere.Web.Services;
public sealed class AccountProvisioning(UserManager<AppUser> users, RoleManager<IdentityRole> roles,
    AppIdentityDbContext identity, AppDbContext db, ITenantAccessService access, AccountMail mail,
    ILogger<AccountProvisioning> logger)
{
    public async Task<bool> Eligible(AppUser user) => await users.IsInRoleAsync(user, PlatformRoles.SuperAdmin) || await users.IsInRoleAsync(user, PlatformRoles.ManagedUser);
    public async Task<bool> CanOnboard(AppUser user, CancellationToken ct) => user.IsActive && user.EmailConfirmed &&
        !await users.IsInRoleAsync(user, PlatformRoles.SuperAdmin) && await users.IsInRoleAsync(user, PlatformRoles.ManagedUser) &&
        await users.IsInRoleAsync(user, PlatformRoles.OrganizationProvisioner) && !await db.OrganizationMembers.AnyAsync(m=>m.UserId==user.Id,ct);
    public async Task<(Guid? Id,string Error)> Onboard(AppUser user, OrganizationForm form, CancellationToken ct)
    {
        await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable,ct);
        if(!await CanOnboard(user,ct))return (null,"Organization creation is not authorized or has already been completed.");
        if(string.IsNullOrWhiteSpace(form.Name)||form.Name.Trim().Length>200||form.Country?.Length>100||!Enum.IsDefined(form.Type))return (null,"Enter valid organization details.");
        var org=new Organization(form.Name.Trim(),form.Type);org.UpdateDetails(null,null,null,null,form.Country?.Trim(),null);
        db.Organizations.Add(org);db.OrganizationMembers.Add(new(org.Id,user.Id,OrganizationRole.OrganizationAdmin));
        await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return (org.Id,"");
    }
    public async Task<(bool Saved,bool Sent,string Message)> CreateAsync(ClaimsPrincipal principal, ProvisionModel form, Guid? org, HttpRequest request, CancellationToken ct)
    {
        var actor=await users.GetUserAsync(principal);
        if(actor is not {IsActive:true,EmailConfirmed:true})return (false,false,"Access denied.");
        if(org is Guid id){var p=await access.CheckAccessAsync(id,cancellationToken:ct);if(!p.IsSuccess||p.Value!.Role!=OrganizationRole.OrganizationAdmin||!Enum.IsDefined(form.Role)||form.Role==OrganizationRole.OrganizationAdmin)return (false,false,"Access denied.");}
        else if(!await users.IsInRoleAsync(actor,PlatformRoles.SuperAdmin))return (false,false,"Access denied.");
        var email=form.Email.Trim();
        if(await users.FindByEmailAsync(email) is not null)return (false,false,"Account cannot be provisioned with this address. Contact authorized support for existing accounts.");
        AppUser user=new(){UserName=email,Email=email,FirstName=form.FirstName.Trim(),LastName=form.LastName.Trim(),IsActive=true,EmailConfirmed=false};
        try
        {
            await using var tx=await identity.Database.BeginTransactionAsync(ct);
            foreach(var role in new[]{PlatformRoles.ManagedUser,PlatformRoles.OrganizationProvisioner})
                if(!await roles.RoleExistsAsync(role) && !(await roles.CreateAsync(new(role))).Succeeded)return (false,false,"Account roles could not be initialized.");
            if(!(await users.CreateAsync(user)).Succeeded)return (false,false,"Account details could not be accepted.");
            if(!(await users.AddToRoleAsync(user,PlatformRoles.ManagedUser)).Succeeded)return (false,false,"Account could not be authorized.");
            if(org is null && !(await users.AddToRoleAsync(user,PlatformRoles.OrganizationProvisioner)).Succeeded)return (false,false,"Onboarding entitlement could not be assigned.");
            if(!(await users.AddClaimsAsync(user,new[]{new Claim("labsphere:provisioned-by",actor.Id),new Claim("labsphere:provisioned-at",DateTimeOffset.UtcNow.ToString("O"))})).Succeeded)return (false,false,"Provisioning history could not be recorded.");
            // Identity transaction is committed last. If business save succeeds but identity commit fails,
            // an orphan membership has no usable account and requires operator reconciliation.
            if(org is Guid tenant){db.OrganizationMembers.Add(new(tenant,user.Id,form.Role));await db.SaveChangesAsync(ct);}
            await tx.CommitAsync(ct);
        }
        catch(Exception ex) when(ex is DbUpdateException or SqlException){logger.LogWarning("Provisioning failed: {Type}",ex.GetType().Name);return (false,false,"Account creation could not be completed. Contact support before retrying.");}
        logger.LogInformation("Provisioned account {AccountId} by {ActorId}",user.Id,actor.Id);
        bool sent=await SendActivation(user,request);
        return (true,sent,sent?"Account created. Activation email sent.":"Account created, but email delivery failed. Ask the recipient to request activation again.");
    }
    public async Task<bool> SendActivation(AppUser user,HttpRequest request)
    {
        if(!user.IsActive||user.EmailConfirmed||await users.HasPasswordAsync(user)||!await users.IsInRoleAsync(user,PlatformRoles.ManagedUser))return false;
        var token=WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(await users.GeneratePasswordResetTokenAsync(user)));
        var path=QueryString.Create(new Dictionary<string,string?>{{"userId",user.Id},{"token",token}});
        try{return await mail.SendAsync(user.Email!,"Activate your LabSphere account","Your administrator has created your account. Open this secure link to set your password and verify your email.\n\n"+mail.AbsoluteLink("/Account/ResetPassword"+path,request));}
        catch(InvalidOperationException){return false;}
    }
    public async Task<bool> AdoptMember(ClaimsPrincipal principal,Guid org,string email,CancellationToken ct)
    {
        var actor=await users.GetUserAsync(principal);var p=await access.CheckAccessAsync(org,cancellationToken:ct);
        if(actor is null||!p.IsSuccess||p.Value!.Role!=OrganizationRole.OrganizationAdmin||p.Value.UserId!=actor.Id)return false;
        var user=await users.FindByEmailAsync(email.Trim());
        if(user is not {IsActive:true,EmailConfirmed:true}||await users.IsInRoleAsync(user,PlatformRoles.SuperAdmin)||await users.IsInRoleAsync(user,PlatformRoles.OrganizationProvisioner))return false;
        var memberships=await db.OrganizationMembers.Where(m=>m.UserId==user.Id).ToListAsync(ct);
        if(memberships.Count!=1||memberships[0].OrganizationId!=org||!memberships[0].IsActive||memberships[0].Role==OrganizationRole.OrganizationAdmin)return false;
        await using var tx=await identity.Database.BeginTransactionAsync(ct);
        if(!await roles.RoleExistsAsync(PlatformRoles.ManagedUser)&&!(await roles.CreateAsync(new(PlatformRoles.ManagedUser))).Succeeded)return false;
        if(!await users.IsInRoleAsync(user,PlatformRoles.ManagedUser)&&!(await users.AddToRoleAsync(user,PlatformRoles.ManagedUser)).Succeeded)return false;
        if(!(await users.AddClaimAsync(user,new Claim("labsphere:legacy-approved-by",actor.Id))).Succeeded)return false;
        await tx.CommitAsync(ct);return true;
    }
    // Explicitly approve an existing, verified institution administrator after offline ownership review.
    public async Task<bool> AdoptAdministrator(ClaimsPrincipal principal,string email,CancellationToken ct)
    {
        var actor=await users.GetUserAsync(principal);if(actor is null||!await users.IsInRoleAsync(actor,PlatformRoles.SuperAdmin))return false;
        var target=await users.FindByEmailAsync(email.Trim());if(target is not {IsActive:true,EmailConfirmed:true}||await users.IsInRoleAsync(target,PlatformRoles.SuperAdmin))return false;
        var memberships=await db.OrganizationMembers.Where(m=>m.UserId==target.Id).ToListAsync(ct);
        if(memberships.Count!=1||!memberships[0].IsActive||memberships[0].Role!=OrganizationRole.OrganizationAdmin)return false;
        await using var tx=await identity.Database.BeginTransactionAsync(ct);
        if(!await roles.RoleExistsAsync(PlatformRoles.ManagedUser)&&!(await roles.CreateAsync(new(PlatformRoles.ManagedUser))).Succeeded)return false;
        if(!await roles.RoleExistsAsync(PlatformRoles.OrganizationProvisioner)&&!(await roles.CreateAsync(new(PlatformRoles.OrganizationProvisioner))).Succeeded)return false;
        foreach(var role in new[]{PlatformRoles.ManagedUser,PlatformRoles.OrganizationProvisioner})if(!await users.IsInRoleAsync(target,role)&&!(await users.AddToRoleAsync(target,role)).Succeeded)return false;
        if(!(await users.AddClaimAsync(target,new Claim("labsphere:legacy-approved-by",actor.Id))).Succeeded)return false;
        await tx.CommitAsync(ct);return true;
    }
}
