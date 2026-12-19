using LabSphere.Infrastructure.Data;
using LabSphere.Infrastructure.Identity;
using LabSphere.Web.ViewModels;
using LabSphere.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace LabSphere.Web.Controllers;
[Authorize(Roles=PlatformRoles.SuperAdmin),ResponseCache(Location=ResponseCacheLocation.None,NoStore=true)]
public sealed class AdminController(UserManager<AppUser> users,AppDbContext db,AccountProvisioning provisioning):Controller
{
    [HttpGet] public async Task<IActionResult> Index(string? search,int page=1,CancellationToken ct=default)
    {
        search=(search??"").Trim();if(search.Length>100)search=search[..100];
        var admins=(await users.GetUsersInRoleAsync(PlatformRoles.OrganizationProvisioner)).Where(u=>search.Length==0||(u.Email??"").Contains(search,StringComparison.OrdinalIgnoreCase)||u.FullName.Contains(search,StringComparison.OrdinalIgnoreCase)).OrderBy(u=>u.Email).ToList();
        page=Math.Clamp(page,1,Math.Max(1,(int)Math.Ceiling(admins.Count/20d)));
        var rows=admins.Skip((page-1)*20).Take(20).Select(u=>new AdminUser(u.Id,u.FullName,u.Email??"",u.IsActive,u.EmailConfirmed)).ToList();
        var orgs=await db.Organizations.AsNoTracking().OrderBy(o=>o.Name).Take(100).Select(o=>new {o.Id,o.Name,o.Type,o.IsActive}).ToListAsync(ct);
        return View(new AdminModel(rows,orgs.Select(o=>new AdminOrganization(o.Id,o.Name,o.Type.ToString(),o.IsActive)).ToList(),search,page,admins.Count,await db.Organizations.CountAsync(ct)));
    }
    [HttpPost] public async Task<IActionResult> Provision(ProvisionModel model,CancellationToken ct)
    {if(!ModelState.IsValid){TempData["Error"]="Check the administrator name and email.";return RedirectToAction(nameof(Index));}var r=await provisioning.CreateAsync(User,model,null,Request,ct);TempData[r.Saved&&r.Sent?"Success":"Error"]=r.Message;return RedirectToAction(nameof(Index));}
    [HttpPost] public async Task<IActionResult> AdoptAdministrator(EmailModel model,CancellationToken ct)
    {var ok=ModelState.IsValid&&await provisioning.AdoptAdministrator(User,model.Email,ct);TempData[ok?"Success":"Error"]=ok?"Legacy administrator authorized.":"Existing account could not be authorized. Check ownership and active administrator membership.";return RedirectToAction(nameof(Index));}
    [HttpPost] public async Task<IActionResult> SetUserStatus(string id,bool active)
    {if(!ModelState.IsValid)return BadRequest();var target=await users.FindByIdAsync(id);if(target is null||!await users.IsInRoleAsync(target,PlatformRoles.OrganizationProvisioner)||await users.IsInRoleAsync(target,PlatformRoles.SuperAdmin))return NotFound();target.IsActive=active;target.UpdatedAt=DateTimeOffset.UtcNow;var r=await users.UpdateSecurityStampAsync(target);TempData[r.Succeeded?"Success":"Error"]=r.Succeeded?"Administrator availability updated.":"Update failed.";return RedirectToAction(nameof(Index));}
    [HttpPost] public async Task<IActionResult> SetOrganizationStatus(Guid id,bool active,CancellationToken ct)
    {if(!ModelState.IsValid)return BadRequest();var org=await db.Organizations.SingleOrDefaultAsync(o=>o.Id==id,ct);if(org is null)return NotFound();if(active)org.Activate();else org.Deactivate();await db.SaveChangesAsync(ct);TempData["Success"]="Organization availability updated.";return RedirectToAction(nameof(Index));}
}
