using System.Text.Json;
using LabSphere.Application.AI;
using LabSphere.Application.Common;
using LabSphere.Application.Operations;
using LabSphere.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LabSphere.Web.Controllers;

[Authorize(Policy="TenantAccount"), ResponseCache(Location=ResponseCacheLocation.None,NoStore=true)]
public sealed class AiController(IAiAssistant assistant,WorkspaceService workspace):Controller
{
    private IActionResult Failure(ErrorCode e)=>e switch{ErrorCode.Unauthenticated=>Challenge(),ErrorCode.Forbidden=>Forbid(),ErrorCode.NotFound=>NotFound(),_=>BadRequest()};
    private async Task<IActionResult?> Load(Guid organizationId,CancellationToken ct)
    {
        var result=await workspace.OverviewAsync(organizationId,ct);
        if(!result.IsSuccess)return Failure(result.Error);
        ViewData["Workspace"]=result.Value;return null;
    }
    [HttpGet]
    public async Task<IActionResult> Index(Guid organizationId,Guid? conversationId,Guid? recordId,string? search,CancellationToken ct)
    {
        var denied=await Load(organizationId,ct);if(denied is not null)return denied;
        var result=await assistant.PageAsync(organizationId,conversationId,recordId,search,ct);
        return result.IsSuccess?View(result.Value):Failure(result.Error);
    }

    [HttpPost,EnableRateLimiting("ai"),RequestSizeLimit(14*1024*1024),RequestFormLimits(MultipartBodyLengthLimit=4*1024*1024+16384)]
    public async Task<IActionResult> Ask(Guid organizationId,[Bind(Prefix="Form")]AiRequest form,List<IFormFile>? uploads,CancellationToken ct)
    {
        var denied=await Load(organizationId,ct);if(denied is not null)return denied;
        var files=uploads??[];
        var evidence=new List<DocumentBytes>();
        if(files.Count>4||files.Sum(f=>f.Length)>12*1024*1024||files.Any(f=>f.Length<=0||f.Length>4*1024*1024))
            ModelState.AddModelError("","Choose up to four files, at most 4 MB each and 12 MB total.");
        if(ModelState.IsValid)
        {
            foreach(var upload in files)
            {
                using var ms=new MemoryStream();await upload.CopyToAsync(ms,ct);
                evidence.Add(new(upload.FileName,ms.ToArray()));
            }
        }
        bool streaming=Request.Headers.Accept.ToString().Contains("application/x-ndjson",StringComparison.OrdinalIgnoreCase);
        if(streaming)
        {
            if(!ModelState.IsValid)return BadRequest(new{message=string.Join(" ",ModelState.Values.SelectMany(v=>v.Errors).Select(e=>string.IsNullOrEmpty(e.ErrorMessage)?"Invalid request.":e.ErrorMessage))});
            Response.ContentType="application/x-ndjson; charset=utf-8";
            Response.Headers["X-Accel-Buffering"]="no";
            HttpContext.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpResponseBodyFeature>()?.DisableBuffering();
            async Task Write(string type,string value,CancellationToken token)
            {
                await Response.WriteAsync(JsonSerializer.Serialize(new{type,value})+"\n",token);
                await Response.Body.FlushAsync(token);
            }
            await Write("progress","Checking access and preparing evidence…",ct);
            var result=await assistant.AskAsync(organizationId,form,evidence,ct,(delta,token)=>Write("delta",delta,token),(status,token)=>Write("progress",status,token));
            if(result.IsSuccess)
                await Write("complete",Url.Action(nameof(Index),new{organizationId,conversationId=result.Value!.Id,recordId=form.RecordId,search=form.Search})!,ct);
            else await Write("error",result.Message,ct);
            return new EmptyResult();
        }
        if(ModelState.IsValid)
        {
            var result=await assistant.AskAsync(organizationId,form,evidence,ct);
            if(result.IsSuccess)return RedirectToAction(nameof(Index),new{organizationId,conversationId=result.Value!.Id,recordId=form.RecordId,search=form.Search});
            if(result.Error is ErrorCode.Forbidden or ErrorCode.Unauthenticated or ErrorCode.NotFound)return Failure(result.Error);
            ModelState.AddModelError("",result.Message);
        }
        var page=await assistant.PageAsync(organizationId,form.ConversationId,form.RecordId,form.Search,ct);
        if(!page.IsSuccess)return Failure(page.Error);
        return View(nameof(Index),page.Value! with {Form=form});
    }
    [HttpPost]
    public async Task<IActionResult> ForgetEvidence(Guid organizationId,Guid conversationId,CancellationToken ct)
    {
        var result=await assistant.ForgetEvidenceAsync(organizationId,conversationId,ct);
        if(result.Error is ErrorCode.Forbidden or ErrorCode.Unauthenticated or ErrorCode.NotFound)return Failure(result.Error);
        TempData[result.IsSuccess?"Success":"Error"]=result.IsSuccess?"Retained attachment evidence removed from this conversation.":result.Message;
        return RedirectToAction(nameof(Index),new{organizationId,conversationId});
    }
    [HttpPost]
    public async Task<IActionResult> Delete(Guid organizationId,Guid conversationId,CancellationToken ct)
    {
        var result=await assistant.DeleteAsync(organizationId,conversationId,ct);
        if(result.Error is ErrorCode.Forbidden or ErrorCode.Unauthenticated or ErrorCode.NotFound)return Failure(result.Error);
        TempData[result.IsSuccess?"Success":"Error"]=result.IsSuccess?"Conversation deleted.":result.Message;
        return RedirectToAction(nameof(Index),new{organizationId});
    }
}
