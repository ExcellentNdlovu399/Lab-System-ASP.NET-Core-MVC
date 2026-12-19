using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Text;
using LabSphere.Application.Common;
using LabSphere.Application.Operations;
using LabSphere.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QRCoder;
namespace LabSphere.Web.Controllers;
[Authorize(Policy="TenantAccount"), ResponseCache(Location=ResponseCacheLocation.None,NoStore=true)]
public sealed class OperationsController(IOperations operations,WorkspaceService workspace, Microsoft.AspNetCore.Identity.UserManager<LabSphere.Infrastructure.Identity.AppUser> users, LabSphere.Infrastructure.Data.AppDbContext db) : Controller
{
    private async Task<IActionResult?> Load(Guid org,CancellationToken ct){var r=await workspace.OverviewAsync(org,ct);if(!r.IsSuccess)return Failure(r.Error);ViewData["Workspace"]=r.Value;return null;}
    private IActionResult Failure(ErrorCode e)=>e switch {ErrorCode.Unauthenticated=>Challenge(),ErrorCode.Forbidden=>Forbid(),ErrorCode.NotFound=>NotFound(),_=>BadRequest()};
    [HttpGet] public async Task<IActionResult> Index(Guid organizationId,string kind="chemicals",string? search=null,string? status=null,int page=1,CancellationToken ct=default)
    {var fail=await Load(organizationId,ct);if(fail is not null)return fail;var r=await operations.List(organizationId,kind,search,status,page,ct);return r.IsSuccess?View(r.Value):Failure(r.Error);}
    [HttpGet] public async Task<IActionResult> Details(Guid organizationId,string kind,Guid id,CancellationToken ct)
    {var fail=await Load(organizationId,ct);if(fail is not null)return fail;var r=await operations.Detail(organizationId,kind,id,ct);if(!r.IsSuccess)return Failure(r.Error);
      var actorIds=r.Value!.History.Select(e=>e.ActorId).Append(r.Value.Record.CreatedBy??r.Value.Record.OwnerId).Append(r.Value.Record.UpdatedBy??"").Distinct().ToList();
      var allowed=await db.OrganizationMembers.Where(m=>m.OrganizationId==organizationId&&actorIds.Contains(m.UserId)).Select(m=>m.UserId).ToListAsync(ct);
      ViewBag.ActorNames=await users.Users.AsNoTracking().Where(u=>allowed.Contains(u.Id)).ToDictionaryAsync(u=>u.Id,u=>u.FullName,ct);
      return View(r.Value);}
    [HttpGet] public async Task<IActionResult> Edit(Guid organizationId,string kind,Guid? id,CancellationToken ct)
    {var fail=await Load(organizationId,ct);if(fail is not null)return fail;var r=await operations.Editor(organizationId,kind,id,ct);return r.IsSuccess?View(r.Value):Failure(r.Error);}
    [HttpPost] public async Task<IActionResult> Edit(Guid organizationId,string kind,[Bind(Prefix="Form")]OperationForm form,CancellationToken ct)
    {var fail=await Load(organizationId,ct);if(fail is not null)return fail;if(ModelState.IsValid){var r=await operations.Save(organizationId,kind,form,ct);if(r.IsSuccess){TempData["Success"]="Record saved.";return RedirectToAction(nameof(Details),new{organizationId,kind,id=r.Value!.Id});}if(r.Error is ErrorCode.Forbidden or ErrorCode.Unauthenticated or ErrorCode.NotFound)return Failure(r.Error);ModelState.AddModelError("",r.Message);}var editor=await operations.Editor(organizationId,kind,form.Id,ct);return editor.IsSuccess?View(editor.Value! with {Form=form}):Failure(editor.Error);}
    [HttpPost] public async Task<IActionResult> Transition(Guid organizationId,string kind,Guid id,string next,string? note,string? version,CancellationToken ct)
    {if(!ModelState.IsValid)return BadRequest("Check the submitted values.");var r=await operations.Transition(organizationId,kind,id,next,note,version,ct);return Back(r,organizationId,kind,id,"Status updated.");}
    [HttpPost] public async Task<IActionResult> Stock(Guid organizationId,Guid id,string type,decimal amount,string note,string? experimentCode,string? version,CancellationToken ct)
    {if(!ModelState.IsValid){TempData["Error"]="Enter a valid movement amount and reason.";return RedirectToAction(nameof(Details),new{organizationId,kind="containers",id});}var r=await operations.Stock(organizationId,id,type,amount,note,experimentCode,version,ct);return Back(r,organizationId,"containers",id,"Stock movement recorded.");}
    [HttpPost,RequestSizeLimit(10*1024*1024)] public async Task<IActionResult> Attach(Guid organizationId,string kind,Guid id,IFormFile? file,CancellationToken ct)
    {if(!ModelState.IsValid)return BadRequest("Check the submitted values.");var detail=await operations.Detail(organizationId,kind,id,ct);if(!detail.IsSuccess)return Failure(detail.Error);if(!detail.Value!.CanEdit)return Forbid();if(file is null||file.Length<=0||file.Length>8*1024*1024){TempData["Error"]="Choose a file under 8 MB.";return RedirectToAction(nameof(Details),new{organizationId,kind,id});}using var stream=new MemoryStream();await file.CopyToAsync(stream,ct);var r=await operations.Attach(organizationId,kind,id,file.FileName,stream.ToArray(),ct);return Back(r,organizationId,kind,id,"Attachment saved.");}
    [HttpGet] public async Task<IActionResult> Download(Guid organizationId,string kind,Guid id,Guid file,CancellationToken ct)
    {var r=await operations.Download(organizationId,kind,id,file,ct);return r.IsSuccess?File(r.Value!.Data,"application/octet-stream",r.Value.Name):Failure(r.Error);}
    [HttpGet] public async Task<IActionResult> Label(Guid organizationId,string kind,Guid id,CancellationToken ct)
    {var r=await operations.Detail(organizationId,kind,id,ct);if(!r.IsSuccess)return Failure(r.Error);var code=r.Value!.Record.Code;using var generator=new QRCodeGenerator();using var data=generator.CreateQrCode(code,QRCodeGenerator.ECCLevel.Q);using var qr=new PngByteQRCode(data);return File(qr.GetGraphic(8),"image/png");}
    [HttpGet] public async Task<IActionResult> Reports(Guid organizationId,CancellationToken ct)
    {var fail=await Load(organizationId,ct);if(fail is not null)return fail;var r=await operations.Overview(organizationId,ct);return r.IsSuccess?View(r.Value):Failure(r.Error);}
    [HttpGet] public async Task<IActionResult> Tools(Guid organizationId,CancellationToken ct)
    {var fail=await Load(organizationId,ct);return fail??View();}
    [HttpGet] public async Task<IActionResult> Export(Guid organizationId,string kind,CancellationToken ct)
    {var r=await operations.Export(organizationId,kind,ct);if(!r.IsSuccess)return Failure(r.Error);var csv=new StringBuilder("Code,Title,Status,Reference,Specification,Location,Quantity,Unit,Due UTC,Created UTC\r\n");foreach(var x in r.Value!){csv.AppendLine(string.Join(",",new[]{x.Code,x.Title,x.Status,x.Reference,x.Specification,x.Location,x.Quantity?.ToString(CultureInfo.InvariantCulture),x.Unit,x.DueAt?.ToString("O"),x.CreatedAt.ToString("O")}.Select(Cell)));}return File(Encoding.UTF8.GetBytes(csv.ToString()),"text/csv; charset=utf-8",$"labsphere-{kind}.csv");}
    private static string Cell(string? value){var s=value??"";if(s.TrimStart().StartsWith('=')||s.TrimStart().StartsWith('+')||s.TrimStart().StartsWith('-')||s.TrimStart().StartsWith('@')||s.StartsWith('\t')||s.StartsWith('\r')||s.StartsWith('\n'))s="'"+s;return "\""+s.Replace("\"","\"\"")+"\"";}
    private IActionResult Back(Result<LabSphere.Domain.Entities.OperationRecord> r,Guid organizationId,string kind,Guid id,string message){if(r.Error is ErrorCode.Forbidden or ErrorCode.Unauthenticated or ErrorCode.NotFound)return Failure(r.Error);TempData[r.IsSuccess?"Success":"Error"]=r.IsSuccess?message:r.Message;return RedirectToAction(nameof(Details),new{organizationId,kind,id});}
}
