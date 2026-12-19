using LabSphere.Application.Common;
using LabSphere.Application.Interfaces;
using LabSphere.Application.Services;
using LabSphere.Infrastructure.Identity;
using LabSphere.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

namespace LabSphere.Web.Controllers;

[Authorize]
public sealed class WorkspaceController(IOrganizationService organizations, WorkspaceService workspace, UserManager<AppUser> users, LabSphere.Application.Operations.IOperations operations, LabSphere.Web.Services.AccountProvisioning provisioning) : Controller
{
    [HttpGet] public async Task<IActionResult> Index(CancellationToken ct)
    {
        if(User.IsInRole(PlatformRoles.SuperAdmin))return RedirectToAction("Index","Admin");
        var user=await users.GetUserAsync(User); ViewBag.CanOnboard=user is not null && await provisioning.CanOnboard(user,ct);
        var result = await organizations.GetMyOrganizationsAsync(ct); if (!result.IsSuccess) return Failure(result.Error);
        return View(result.Value);
    }
    [HttpGet] public async Task<IActionResult> Create(CancellationToken ct)
    {var u=await users.GetUserAsync(User);return u is not null && await provisioning.CanOnboard(u,ct)?View(new OrganizationForm()):Forbid();}
    [HttpPost] public async Task<IActionResult> Create(OrganizationForm model, CancellationToken ct)
    {
        var u=await users.GetUserAsync(User);if(u is null||!await provisioning.CanOnboard(u,ct))return Forbid();
        if(!ModelState.IsValid)return View(model);
        var result=await provisioning.Onboard(u,model,ct);
        if(result.Id is null){ModelState.AddModelError("",result.Error);return View(model);}
        TempData["Success"]="Your workspace is ready.";return RedirectToAction(nameof(Dashboard),new{organizationId=result.Id});
    }
    [HttpGet] public async Task<IActionResult> Dashboard(Guid organizationId, CancellationToken ct)
    {
        var failure = await LoadWorkspace(organizationId, ct); if(failure is not null) return failure;
        var ops=await operations.Overview(organizationId,ct); if(!ops.IsSuccess)return Failure(ops.Error); ViewData["Operations"]=ops.Value; return View(ViewData["Workspace"]);
    }
    [HttpGet] public async Task<IActionResult> Laboratories(Guid organizationId, string? search, string? status, Guid? departmentId, int page = 1, CancellationToken ct = default)
    {
        var failure = await LoadWorkspace(organizationId, ct); if (failure is not null) return failure;
        var result = await workspace.LaboratoriesAsync(organizationId, search, status, departmentId, page, ct); if (!result.IsSuccess) return Failure(result.Error);
        ViewBag.DepartmentOptions = (await workspace.DepartmentOptionsAsync(organizationId, ct)).Value;
        return View(result.Value);
    }
    [HttpGet] public async Task<IActionResult> Laboratory(Guid organizationId, Guid id, CancellationToken ct)
    {
        var failure = await LoadWorkspace(organizationId, ct); if (failure is not null) return failure;
        var result = await workspace.LaboratoryAsync(organizationId, id, ct); if (!result.IsSuccess) return Failure(result.Error); return View(result.Value);
    }
    [HttpGet] public async Task<IActionResult> EditLaboratory(Guid organizationId, Guid? id, CancellationToken ct)
    {
        var failure = await LoadWorkspace(organizationId, ct, true); if (failure is not null) return failure;
        var model = new LaboratoryForm();
        if (id.HasValue)
        {
            var result = await workspace.LaboratoryAsync(organizationId, id.Value, ct); if (!result.IsSuccess) return Failure(result.Error);
            var l = result.Value!; model = new() { LabId = l.Id, Name = l.Name, Code = l.Code, DepartmentId = l.DepartmentId, Description = l.Description, Building = l.Building, RoomNumber = l.RoomNumber, Capacity = l.Capacity };
        }
        ViewBag.DepartmentOptions = (await workspace.DepartmentOptionsAsync(organizationId, ct)).Value; return View(model);
    }
    [HttpPost] public async Task<IActionResult> EditLaboratory(Guid organizationId, LaboratoryForm model, CancellationToken ct)
    {
        var failure = await LoadWorkspace(organizationId, ct, true); if (failure is not null) return failure;
        ViewBag.DepartmentOptions = (await workspace.DepartmentOptionsAsync(organizationId, ct)).Value;
        if (!ModelState.IsValid) return View(model);
        try { var result = await workspace.SaveLaboratoryAsync(organizationId, model.LabId, model.ToRequest(), ct); if (result.IsSuccess) { TempData["Success"] = "Laboratory saved."; return RedirectToAction(nameof(Laboratory), new { organizationId, id = result.Value!.Id }); } if (result.Error is ErrorCode.Forbidden or ErrorCode.Unauthenticated) return Failure(result.Error); ModelState.AddModelError("", result.Message); }
        catch (DbUpdateException ex) when (IsDuplicate(ex)) { ModelState.AddModelError("", "The laboratory code already exists."); }
        return View(model);
    }
    [HttpPost] public async Task<IActionResult> SetLabStatus(Guid organizationId, Guid id, bool active, CancellationToken ct)
    {if(!ModelState.IsValid)return BadRequest("Check the submitted values.");
        var result = await workspace.SetLabStatusAsync(organizationId, id, active, ct); if (!result.IsSuccess) return Failure(result.Error); TempData["Success"] = "Laboratory status updated."; return RedirectToAction(nameof(Laboratory), new { organizationId, id });
    }
    [HttpGet] public async Task<IActionResult> Departments(Guid organizationId, string? search, int page = 1, CancellationToken ct = default)
    {
        var failure = await LoadWorkspace(organizationId, ct); if (failure is not null) return failure;
        var result = await workspace.DepartmentsAsync(organizationId, search, page, ct); return result.IsSuccess ? View(result.Value) : Failure(result.Error);
    }
    [HttpPost] public async Task<IActionResult> SaveDepartment(Guid organizationId, DepartmentForm model, CancellationToken ct)
    {
        var failure = await LoadWorkspace(organizationId, ct, true); if (failure is not null) return failure;
        if (!ModelState.IsValid) { TempData["Error"] = "Check the department name and description."; return RedirectToAction(nameof(Departments), new { organizationId }); }
        try { var result = await workspace.SaveDepartmentAsync(organizationId, model.DepartmentId, model.Name, model.Description, ct); TempData[result.IsSuccess ? "Success" : "Error"] = result.IsSuccess ? "Department saved." : result.Message; }
        catch (DbUpdateException ex) when (IsDuplicate(ex)) { TempData["Error"] = "That department already exists."; }
        return RedirectToAction(nameof(Departments), new { organizationId });
    }
    [HttpGet] public async Task<IActionResult> Members(Guid organizationId, int page = 1, CancellationToken ct = default)
    {
        var failure = await LoadWorkspace(organizationId, ct); if (failure is not null) return failure;
        var result = await workspace.MembersAsync(organizationId, page, ct); if (!result.IsSuccess) return Failure(result.Error);
        var ids = result.Value!.Items.Select(m => m.UserId).ToList();
        var accounts = await users.Users.AsNoTracking().Where(u => ids.Contains(u.Id)).ToDictionaryAsync(u => u.Id, ct);
        var items = result.Value.Items.Select(m => new MemberDisplay(m, accounts.TryGetValue(m.UserId, out var u) ? u.FullName : "Unavailable account", u?.Email ?? "", u?.EmailConfirmed ?? false)).ToList();
        return View(new MembersModel(result.Value, items));
    }
    [HttpPost] public async Task<IActionResult> AddMember(Guid organizationId, ProvisionModel model, CancellationToken ct)
    {
        var permission=await workspace.MembersAsync(organizationId,1,ct);if(!permission.IsSuccess)return Failure(permission.Error);
        if(!ModelState.IsValid){TempData["Error"]="Enter valid names, email and role.";return RedirectToAction(nameof(Members),new{organizationId});}
        var result=await provisioning.CreateAsync(User,model,organizationId,Request,ct);
        TempData[result.Saved&&result.Sent?"Success":"Error"]=result.Message;
        return RedirectToAction(nameof(Members),new{organizationId});
    }
    [HttpPost] public async Task<IActionResult> AdoptMember(Guid organizationId, EmailModel model,CancellationToken ct)
    {
        var p=await workspace.MembersAsync(organizationId,1,ct);if(!p.IsSuccess)return Failure(p.Error);
        bool ok=ModelState.IsValid&&await provisioning.AdoptMember(User,organizationId,model.Email,ct);
        TempData[ok?"Success":"Error"]=ok?"Existing member authorized.":"Existing account cannot be authorized. Check membership and identity with your administrator.";
        return RedirectToAction(nameof(Members),new{organizationId});
    }
    [HttpPost] public async Task<IActionResult> SetMemberStatus(Guid organizationId, Guid id, bool active, CancellationToken ct)
    {if(!ModelState.IsValid)return BadRequest("Check the submitted values.");
        var result = await workspace.SetMemberStatusAsync(organizationId, id, active, ct); if (!result.IsSuccess) return Failure(result.Error); TempData["Success"] = "Membership updated."; return RedirectToAction(nameof(Members), new { organizationId });
    }
    private async Task<IActionResult?> LoadWorkspace(Guid id, CancellationToken ct, bool manage = false)
    {
        var result = await workspace.OverviewAsync(id, ct); if (!result.IsSuccess) return Failure(result.Error); if (manage && !result.Value!.CanManage) return Forbid();
        ViewData["Workspace"] = result.Value; return null;
    }
    private IActionResult Failure(ErrorCode code) => code switch { ErrorCode.Unauthenticated => User.Identity?.IsAuthenticated==true ? Forbid() : Challenge(), ErrorCode.Forbidden => Forbid(), ErrorCode.NotFound => NotFound(), _ => BadRequest() };
    private static bool IsDuplicate(DbUpdateException ex) => ex.InnerException is SqlException { Number: 2601 or 2627 };
}
