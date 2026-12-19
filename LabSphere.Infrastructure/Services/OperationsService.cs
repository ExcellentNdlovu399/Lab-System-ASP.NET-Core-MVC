using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Text.Json;
using LabSphere.Application.Common;
using LabSphere.Application.Interfaces;
using LabSphere.Application.Operations;
using LabSphere.Domain.Entities;
using LabSphere.Domain.Enums;
using LabSphere.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
namespace LabSphere.Infrastructure.Services;
public sealed class OperationsService(AppDbContext db, ITenantAccessService access) : IOperations
{
    private IQueryable<OperationRecord> Query(Guid org,string kind) => db.OperationRecords.Where(x=>x.OrganizationId==org && x.Kind==kind);
    private IQueryable<OperationRecord> Visible(Guid org,OrganizationMember member)=>RecordVisibility.Filter(db.OperationRecords.Where(x=>x.OrganizationId==org),member);
    private static Result<T> Fail<T>(ErrorCode error,string message) where T:class => Result<T>.Failure(error,message);
    private static Result<T> Bad<T>(string message) where T:class => Fail<T>(ErrorCode.Validation,message);
    private static Result<T> Denied<T>() where T:class => Fail<T>(ErrorCode.Forbidden,"You do not have permission for this operation.");
    private static Result<T> Missing<T>() where T:class => Fail<T>(ErrorCode.NotFound,"Record not found.");
    private static bool Manager(OrganizationRole role) => role is OrganizationRole.OrganizationAdmin or OrganizationRole.LabManager;
    private static bool CanEdit(Module m,OperationRecord r,OrganizationMember user) => m.CanWrite(user.Role) && (Manager(user.Role) || r.OwnerId==user.UserId || user.Role is OrganizationRole.InventoryManager or OrganizationRole.LabTechnician or OrganizationRole.SafetyOfficer) && r.Status is not ("Approved" or "Submitted" or "Archived" or "Disposed" or "Retired" or "Released" or "Completed" or "Received" or "Cancelled") || (m.Key=="samples" && r.Status=="Received" && m.CanWrite(user.Role) && (Manager(user.Role)||r.OwnerId==user.UserId||user.Role==OrganizationRole.LabTechnician));
    private static bool CanStock(Module m,OperationRecord r,OrganizationMember u) => m.Key=="containers" && (m.CanWrite(u.Role) || ((u.Role is OrganizationRole.Researcher or OrganizationRole.Student or OrganizationRole.Supervisor) && r.Status=="Available")) && r.Status!="Disposed";
    private static IReadOnlyList<string> Next(Module m, OperationRecord r, OrganizationMember u)
    {
        bool edit = CanEdit(m,r,u), review = m.CanReview(u.Role) && r.OwnerId!=u.UserId;
        string[] next = r.Kind switch {
            "experiments" or "tests" => r.Status switch {"Draft"=>["In progress","Submitted"],"In progress"=>["Submitted"],"Submitted" when review=>["Approved","Revision required"],"Revision required"=>["In progress","Submitted"],"Approved" when Manager(u.Role)=>["Archived"],_=>[]},
            "quality" or "documents" or "purchases" => r.Status switch {"Draft"=>["Submitted"],"Submitted" when review=>["Approved","Revision required"],"Revision required"=>["Submitted"],"Approved" when r.Kind=="purchases" && m.CanWrite(u.Role)=>["Ordered","Cancelled"],"Ordered"=>["Received","Cancelled"],"Approved" when Manager(u.Role)=>["Archived"],_=>[]},
            "containers" => r.Status switch {"Available"=>["Quarantined"],"Quarantined"=>r.Quantity==0?["Available","Disposed"]:["Available"],_=>[]},
            "equipment" => r.Status switch {"Operational"=>["Maintenance","Retired"],"Maintenance"=>["Operational","Retired"],_=>[]},
            "bookings"=>r.Status=="Reserved"?["Completed","Cancelled"]:[],
            "samples"=>r.Status switch {"Received"=>["In testing"],"In testing" when Manager(u.Role)||u.Role==OrganizationRole.Supervisor=>["Reviewed"],"Reviewed" when Manager(u.Role)||u.Role==OrganizationRole.Supervisor=>["Released"],"Released" when Manager(u.Role)||u.Role==OrganizationRole.LabTechnician=>["Disposed"],_=>[]},
            "chemicals" => r.Status=="Active"?["Archived"]:[],
            "suppliers" => r.Status=="Active"?["Inactive"]:["Active"],
            "maintenance" => r.Status switch {"Scheduled"=>["In progress","Cancelled"],"In progress"=>["Completed","Cancelled"],_=>[]},
            "projects" => r.Status switch {"Planned"=>["In progress"],"In progress"=>["Completed"],"Completed" when Manager(u.Role)=>["Archived"],_=>[]},
            "tasks" => r.Status switch {"Open"=>["In progress","Cancelled"],"In progress"=>["Completed","Cancelled"],_=>[]},
            "risks" => r.Status switch {"Open"=>["In review"],"In review" when Manager(u.Role)||u.Role==OrganizationRole.SafetyOfficer=>["Closed"],_=>[]},
            "incidents" => r.Status switch {"Open"=>["Investigating"],"Investigating" when Manager(u.Role)||u.Role==OrganizationRole.SafetyOfficer=>["Resolved"],_=>[]},
            "waste" => r.Status switch {"Stored"=>["Collected"],"Collected"=>["Disposed"],_=>[]},
            "reactions" => r.Status switch {"Draft"=>["Recorded"],"Recorded"=>["Archived"],_=>[]},
            _ => []
        };
        if (r.Status=="Submitted") return review?next:[];
        return edit || (m.CanWrite(u.Role) && (Manager(u.Role)||r.OwnerId==u.UserId||u.Role is OrganizationRole.LabTechnician or OrganizationRole.InventoryManager or OrganizationRole.SafetyOfficer||(u.Role==OrganizationRole.Supervisor&&r.Kind=="samples"))) ? next : [];
    }
    public async Task<Result<RecordPage>> List(Guid org,string kind,string? search,string? status,int page,CancellationToken ct)
    {
        var p=await access.CheckAccessAsync(org,cancellationToken:ct); if(!p.IsSuccess)return Fail<RecordPage>(p.Error,p.Message);
        var m=Modules.Find(kind); if(m is null)return Missing<RecordPage>();
        search=(search??"").Trim(); if(search.Length>100)search=search[..100]; status=m.States.Contains(status)?status:"";
        if(!m.CanRead(p.Value!.Role))return Denied<RecordPage>();
        var q=Visible(org,p.Value!).Where(x=>x.Kind==kind).AsNoTracking(); if(search.Length>0)q=q.Where(x=>x.Title.Contains(search)||x.Code.Contains(search)||(x.Reference!=null&&x.Reference.Contains(search)));
        if(status!.Length>0)q=q.Where(x=>x.Status==status);
        int total=await q.CountAsync(ct); page=Math.Clamp(page,1,Math.Max(1,(int)Math.Ceiling(total/20d)));
        var items=await q.OrderByDescending(x=>x.CreatedAt).ThenBy(x=>x.Id).Skip((page-1)*20).Take(20).ToListAsync(ct);
        var labs=await db.Laboratories.Where(x=>x.OrganizationId==org).ToDictionaryAsync(x=>x.Id,x=>x.Name,ct);
        return Result<RecordPage>.Success(new(m,items,total,page,search,status,m.CanWrite(p.Value!.Role),labs));
    }
    public async Task<Result<RecordDetail>> Detail(Guid org,string kind,Guid id,CancellationToken ct)
    {
        var p=await access.CheckAccessAsync(org,cancellationToken:ct);if(!p.IsSuccess)return Fail<RecordDetail>(p.Error,p.Message);
        var m=Modules.Find(kind);var r=await Visible(org,p.Value!).Where(x=>x.Kind==kind).AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id,ct);if(m is null||r is null)return Missing<RecordDetail>();
        var lab=await db.Laboratories.Where(x=>x.OrganizationId==org&&x.Id==r.LaboratoryId).Select(x=>x.Name).FirstOrDefaultAsync(ct);
        var related=await Visible(org,p.Value!).Where(x=>x.Id==r.RelatedId).Select(x=>x.Title).FirstOrDefaultAsync(ct);
        var history=await db.OperationEvents.AsNoTracking().Where(x=>x.OrganizationId==org&&x.RecordId==id).OrderByDescending(x=>x.CreatedAt).Take(200).ToListAsync(ct);
        var files=await db.OperationAttachments.Where(x=>x.OrganizationId==org&&x.RecordId==id).OrderByDescending(x=>x.CreatedAt).Select(x=>new FileInfoDto(x.Id,x.FileName,x.CreatedAt)).ToListAsync(ct);
        return Result<RecordDetail>.Success(new(m,r,lab,related,CanEdit(m,r,p.Value!),CanStock(m,r,p.Value!),m.CanWrite(p.Value!.Role),Next(m,r,p.Value!),history,files));
    }
    public async Task<Result<EditorModel>> Editor(Guid org,string kind,Guid? id,CancellationToken ct)
    {
        var p=await access.CheckAccessAsync(org,cancellationToken:ct);if(!p.IsSuccess)return Fail<EditorModel>(p.Error,p.Message);
        var m=Modules.Find(kind);if(m is null)return Missing<EditorModel>(); if(!m.CanWrite(p.Value!.Role))return Denied<EditorModel>();
        var f=new OperationForm {Code=$"{kind[..Math.Min(3,kind.Length)].ToUpperInvariant()}-{Guid.NewGuid().ToString("N")[..10].ToUpperInvariant()}"};
        if(id.HasValue){var r=await Visible(org,p.Value!).Where(x=>x.Kind==kind).AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id,ct);if(r is null)return Missing<EditorModel>();if(!CanEdit(m,r,p.Value!))return Denied<EditorModel>();f=new(){Id=r.Id,Title=r.Title,Code=r.Code,LaboratoryId=r.LaboratoryId,RelatedId=r.RelatedId,Reference=r.Reference,Specification=r.Specification,Location=r.Location,Notes=r.Notes,Outcome=r.Outcome,Unit=r.Unit,Quantity=r.Quantity,Threshold=r.Threshold,DueAt=r.DueAt?.UtcDateTime,EndAt=r.EndAt?.UtcDateTime,Version=Convert.ToBase64String(r.Version)};}
        var labs=await db.Laboratories.Where(x=>x.OrganizationId==org&&(x.IsActive||x.Id==f.LaboratoryId)).OrderBy(x=>x.Name).Select(x=>new Option(x.Id,x.Name)).ToListAsync(ct);
        var related=await Visible(org,p.Value!).Where(x=>x.Kind==m.Related).OrderBy(x=>x.Title).Select(x=>new Option(x.Id,x.Code+" · "+x.Title)).ToListAsync(ct);
        return Result<EditorModel>.Success(new(m,f,labs,related));
    }
    private static DateTimeOffset? Utc(DateTime? value)=>value.HasValue?new DateTimeOffset(DateTime.SpecifyKind(value.Value,DateTimeKind.Utc)):null;
    private static bool VersionMatches(OperationRecord r,string? version)=>Convert.ToBase64String(r.Version)==version;
    private void Log(OperationRecord r,OrganizationMember u,string action,string note,decimal? delta=null,decimal? balance=null)=>db.OperationEvents.Add(new(r.OrganizationId,r.Id,u.UserId,action,note,delta,balance,JsonSerializer.Serialize(new {r.Title,r.Status,r.Reference,r.Specification,r.Location,r.Notes,r.Outcome,r.Quantity,r.Unit,r.Threshold,r.LaboratoryId,r.RelatedId,r.DueAt,r.EndAt})));
    private async Task<Result<OperationRecord>> Commit(OperationRecord r,CancellationToken ct)
    {
        try{await db.SaveChangesAsync(ct);return Result<OperationRecord>.Success(r);}
        catch(DbUpdateConcurrencyException){return Fail<OperationRecord>(ErrorCode.Conflict,"Record changed. Reload and try again.");}
        catch(DbUpdateException e) when(e.InnerException is SqlException {Number:2601 or 2627 or 547 or 1205}){return Fail<OperationRecord>(ErrorCode.Conflict,"A conflicting record or relationship exists. Reload and check your input.");}
    }
    public async Task<Result<OperationRecord>> Save(Guid org,string kind,OperationForm f,CancellationToken ct)
    {
        var p=await access.CheckAccessAsync(org,cancellationToken:ct);if(!p.IsSuccess)return Fail<OperationRecord>(p.Error,p.Message);
        var m=Modules.Find(kind);if(m is null)return Missing<OperationRecord>();var u=p.Value!;if(!m.CanWrite(u.Role))return Denied<OperationRecord>();
        var errors=new List<ValidationResult>();if(!Validator.TryValidateObject(f,new ValidationContext(f),errors,true)||string.IsNullOrWhiteSpace(f.Title)||string.IsNullOrWhiteSpace(f.Code))return Bad<OperationRecord>("Enter a title and valid identifier; check field lengths.");
        if(f.Quantity is <0 or >999999999m || f.Threshold is <0 or >999999999m || (f.Quantity.HasValue&&decimal.Round(f.Quantity.Value,6)!=f.Quantity.Value)||(f.Threshold.HasValue&&decimal.Round(f.Threshold.Value,6)!=f.Threshold.Value))return Bad<OperationRecord>("Use non-negative quantities with up to six decimal places.");
        await using var transaction=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable,ct);
        OperationRecord? existing=f.Id.HasValue?await Visible(org,u).Where(x=>x.Kind==kind).SingleOrDefaultAsync(x=>x.Id==f.Id,ct):null;
        if(f.Id.HasValue&&existing is null)return Missing<OperationRecord>(); if(existing is not null&&(!CanEdit(m,existing,u)))return Denied<OperationRecord>();
        if(existing is not null&&!VersionMatches(existing,f.Version))return Fail<OperationRecord>(ErrorCode.Conflict,"Record changed. Reload before editing.");
        var previousLab=existing?.LaboratoryId;
        if(f.LaboratoryId.HasValue&&!await db.Laboratories.AnyAsync(x=>x.OrganizationId==org&&x.Id==f.LaboratoryId&&(x.IsActive||x.Id==previousLab),ct))return Bad<OperationRecord>("Select an active laboratory in this workspace.");
        if(m.Related is null&&f.RelatedId.HasValue)return Bad<OperationRecord>("Unexpected related record.");
        OperationRecord? related=null;if(f.RelatedId.HasValue){related=await Visible(org,u).Where(x=>x.Kind==m.Related).SingleOrDefaultAsync(x=>x.Id==f.RelatedId,ct);if(related is null)return Bad<OperationRecord>("Related record is unavailable in this workspace.");}
        if((kind is "containers" or "bookings" or "maintenance" or "tests" or "reactions") && related is null)return Bad<OperationRecord>("Select the required related record.");
        if(kind=="containers"&&(f.LaboratoryId is null||related?.Status!="Active"&&existing is null||existing is null&&(!f.Quantity.HasValue||!new[]{"mg","g","kg","µL","mL","L","piece"}.Contains(f.Unit))))return Bad<OperationRecord>("Select a laboratory, active chemical, initial balance and valid unit.");
        if(kind=="tests" && (related?.Status is "Released" or "Disposed"))return Bad<OperationRecord>("Tests cannot be registered or changed for a released or disposed sample.");
        if(kind=="containers"&&existing is not null&&(existing.RelatedId!=f.RelatedId||existing.Unit!=f.Unit))return Bad<OperationRecord>("Container chemical and measurement unit cannot change.");
        if(kind=="bookings"){
            if(related?.Status!="Operational"||!f.DueAt.HasValue||!f.EndAt.HasValue||f.EndAt<=f.DueAt||Utc(f.DueAt)<DateTimeOffset.UtcNow)return Bad<OperationRecord>("Choose an operational instrument and a future start/end interval.");
            var start=Utc(f.DueAt);var end=Utc(f.EndAt);if(await Query(org,kind).AnyAsync(x=>x.RelatedId==f.RelatedId&&x.Status=="Reserved"&&x.Id!=f.Id&&x.DueAt<end&&x.EndAt>start,ct))return Fail<OperationRecord>(ErrorCode.Conflict,"The instrument is already reserved during this interval.");
        }
        var code=f.Code.Trim().ToUpperInvariant();if(existing is not null&&existing.Code!=code)return Bad<OperationRecord>("Record identifiers cannot be changed.");
        if(existing is null&&await Query(org,kind).AnyAsync(x=>x.Code==code,ct))return Fail<OperationRecord>(ErrorCode.Conflict,"That record identifier already exists.");
        var r=existing??new OperationRecord(org,kind,code,f.Title.Trim(),u.UserId){Status=m.States[0]};
        r.Title=f.Title.Trim();r.LaboratoryId=f.LaboratoryId;r.RelatedId=f.RelatedId;r.Reference=f.Reference?.Trim();r.Specification=f.Specification?.Trim();r.Location=f.Location?.Trim();r.Notes=f.Notes?.Trim();r.Outcome=f.Outcome?.Trim();r.DueAt=m.Due is null?null:Utc(f.DueAt);r.EndAt=m.End is null?null:Utc(f.EndAt);
        if(kind!="containers"||existing is null){r.Quantity=m.Quantity is null?null:f.Quantity;r.Unit=m.Quantity is null?null:f.Unit;}
        r.Threshold=kind=="containers"?f.Threshold:null;
        if(existing is null)db.OperationRecords.Add(r);
        Log(r,u,existing is null?"Created":"Edited",existing is null?"Record registered.":"Details updated.",kind=="containers"&&existing is null?r.Quantity:null,kind=="containers"&&existing is null?r.Quantity:null);
        var result=await Commit(r,ct);if(result.IsSuccess)await transaction.CommitAsync(ct);return result;
    }
    public async Task<Result<OperationRecord>> Transition(Guid org,string kind,Guid id,string next,string? note,string? version,CancellationToken ct)
    {
        var p=await access.CheckAccessAsync(org,cancellationToken:ct);if(!p.IsSuccess)return Fail<OperationRecord>(p.Error,p.Message);var m=Modules.Find(kind);var r=await Visible(org,p.Value!).Where(x=>x.Kind==kind).SingleOrDefaultAsync(x=>x.Id==id,ct);if(m is null||r is null)return Missing<OperationRecord>();
        if(!VersionMatches(r,version))return Fail<OperationRecord>(ErrorCode.Conflict,"Record changed. Reload and try again.");if(!Next(m,r,p.Value!).Contains(next))return Denied<OperationRecord>();
        if(string.IsNullOrWhiteSpace(note)||note.Length>2000)return Bad<OperationRecord>("Provide a decision or custody note (up to 2,000 characters).");
        if(next=="Submitted"&&(kind is "experiments" or "tests")&&string.IsNullOrWhiteSpace(r.Outcome))return Bad<OperationRecord>("Record results before submitting for review.");
        if(kind=="samples"&&next=="Released"&&(!await Query(org,"tests").AnyAsync(x=>x.RelatedId==id&&x.Status=="Approved",ct)||await Query(org,"tests").AnyAsync(x=>x.RelatedId==id&&x.Status!="Approved"&&x.Status!="Archived",ct)))return Bad<OperationRecord>("At least one approved test and no pending tests are required before release.");
        var old=r.Status;r.Status=next;Log(r,p.Value!,old+" → "+next,note.Trim());return await Commit(r,ct);
    }
    public async Task<Result<OperationRecord>> Stock(Guid org,Guid id,string type,decimal amount,string note,string? experimentCode,string? version,CancellationToken ct)
    {
        var p=await access.CheckAccessAsync(org,cancellationToken:ct);if(!p.IsSuccess)return Fail<OperationRecord>(p.Error,p.Message);var m=Modules.Find("containers")!;var r=await Visible(org,p.Value!).Where(x=>x.Kind=="containers").SingleOrDefaultAsync(x=>x.Id==id,ct);if(r is null)return Missing<OperationRecord>();if(!CanStock(m,r,p.Value!))return Denied<OperationRecord>();
        if(!VersionMatches(r,version))return Fail<OperationRecord>(ErrorCode.Conflict,"Balance changed. Reload before recording movement.");
        if(amount<=0||amount>999999999m||decimal.Round(amount,6)!=amount||string.IsNullOrWhiteSpace(note)||note.Length>1700||type is not ("Receipt" or "Consumption" or "Disposal" or "Correction +" or "Correction -"))return Bad<OperationRecord>("Enter a positive amount, movement type and reason.");
        if(!m.CanWrite(p.Value!.Role)&&type!="Consumption")return Denied<OperationRecord>();
        if(type=="Consumption"&&(r.Status!="Available"||r.DueAt<=DateTimeOffset.UtcNow))return Bad<OperationRecord>("Expired or quarantined stock cannot be consumed.");
        OperationRecord? experiment=null;
        if(!string.IsNullOrWhiteSpace(experimentCode)) { var expCode=experimentCode.Trim().ToUpperInvariant();experiment=await Visible(org,p.Value!).Where(x=>x.Kind=="experiments").SingleOrDefaultAsync(x=>x.Code==expCode&&x.Status=="In progress",ct); if(experiment is null || (!m.CanWrite(p.Value!.Role)&&experiment.OwnerId!=p.Value.UserId) || (experiment.LaboratoryId.HasValue&&experiment.LaboratoryId!=r.LaboratoryId))return Bad<OperationRecord>("Choose an in-progress experiment you can use in this laboratory."); }
        if(!m.CanWrite(p.Value!.Role)&&experiment is null)return Bad<OperationRecord>("Enter your in-progress experiment identifier.");
        decimal delta=type is "Receipt" or "Correction +"?amount:-amount;try{r.MoveStock(delta);}catch(InvalidOperationException e){return Bad<OperationRecord>(e.Message);}Log(r,p.Value!,type,note.Trim()+(experiment is null?"":$" | Experiment {experiment.Code}"),delta,r.Quantity);if(experiment is not null&&type=="Consumption")Log(experiment,p.Value!,"Chemical consumed",$"{r.Code}: {amount} {r.Unit}. {note.Trim()}");return await Commit(r,ct);
    }
    public async Task<Result<OperationRecord>> Attach(Guid org,string kind,Guid id,string name,byte[] data,CancellationToken ct)
    {
        var p=await access.CheckAccessAsync(org,cancellationToken:ct);if(!p.IsSuccess)return Fail<OperationRecord>(p.Error,p.Message);var m=Modules.Find(kind);var r=await Visible(org,p.Value!).Where(x=>x.Kind==kind).SingleOrDefaultAsync(x=>x.Id==id,ct);if(m is null||r is null)return Missing<OperationRecord>();if(!CanEdit(m,r,p.Value!))return Denied<OperationRecord>();
        if(!AttachmentValidation.TryValidate(name,data,8*1024*1024,out var error))return Bad<OperationRecord>(error);
        if(await db.OperationAttachments.CountAsync(x=>x.OrganizationId==org&&x.RecordId==id,ct)>=20)return Bad<OperationRecord>("Maximum 20 attachments per record.");
        db.OperationAttachments.Add(new(org,id,name,data));Log(r,p.Value!,"Attachment added",name);return await Commit(r,ct);
    }
    public async Task<Result<DocumentBytes>> Download(Guid org,string kind,Guid id,Guid file,CancellationToken ct)
    {
        var p=await access.CheckAccessAsync(org,cancellationToken:ct);if(!p.IsSuccess)return Fail<DocumentBytes>(p.Error,p.Message);
        if(!await Visible(org,p.Value!).AnyAsync(x=>x.Kind==kind&&x.Id==id,ct))return Missing<DocumentBytes>();var a=await db.OperationAttachments.AsNoTracking().SingleOrDefaultAsync(x=>x.OrganizationId==org&&x.RecordId==id&&x.Id==file,ct);return a is null?Missing<DocumentBytes>():Result<DocumentBytes>.Success(new(a.FileName,a.Data));
    }
    public async Task<Result<OperationsOverview>> Overview(Guid org,CancellationToken ct)
    {
        var p=await access.CheckAccessAsync(org,cancellationToken:ct);if(!p.IsSuccess)return Fail<OperationsOverview>(p.Error,p.Message);
        var q=Visible(org,p.Value!).AsNoTracking();var counts=await q.GroupBy(x=>x.Kind).Select(x=>new {Key=x.Key,Total=x.Count()}).ToDictionaryAsync(x=>x.Key,x=>x.Total,ct);
        var now=DateTimeOffset.UtcNow;var until=now.AddDays(30);var candidates=await q.Where(x=>x.Status=="Submitted"||(x.Kind=="containers"&&x.Status!="Disposed"&&x.Quantity<=x.Threshold)||(x.DueAt<=until&&x.Status!="Archived"&&x.Status!="Disposed"&&x.Status!="Completed"&&x.Status!="Cancelled"&&(x.Status!="Received"||x.Kind=="samples")&&x.Status!="Retired"&&x.Status!="Released"&&x.Status!="Resolved"&&x.Status!="Closed"&&x.Status!="Approved")).OrderBy(x=>x.DueAt).Take(100).ToListAsync(ct);
        var alerts=candidates.Select(x=>new AlertItem(x.Id,x.Kind,x.Code,x.Title,x.Status=="Submitted"?"Awaiting review":x.Kind=="containers"&&x.Quantity<=x.Threshold?"Low stock":x.DueAt<now?"Past due / expired":"Due within 30 days",x.DueAt)).ToList();
        return Result<OperationsOverview>.Success(new(Modules.All.Where(m=>m.CanRead(p.Value!.Role)).Select(m=>new ModuleCount(m.Key,m.Name,counts.GetValueOrDefault(m.Key))).ToList(),alerts,await q.OrderByDescending(x=>x.UpdatedAt??x.CreatedAt).Take(12).ToListAsync(ct)));
    }
    public async Task<Result<IReadOnlyList<OperationRecord>>> Export(Guid org,string kind,CancellationToken ct)
    {
        var p=await access.CheckAccessAsync(org,cancellationToken:ct);if(!p.IsSuccess)return Fail<IReadOnlyList<OperationRecord>>(p.Error,p.Message);if(Modules.Find(kind) is not { } m)return Missing<IReadOnlyList<OperationRecord>>();if(!m.CanRead(p.Value!.Role))return Denied<IReadOnlyList<OperationRecord>>();var q=Visible(org,p.Value!).Where(x=>x.Kind==kind).AsNoTracking();if(await q.CountAsync(ct)>10000)return Bad<IReadOnlyList<OperationRecord>>("Export limit is 10,000 records.");return Result<IReadOnlyList<OperationRecord>>.Success(await q.OrderBy(x=>x.Code).ToListAsync(ct));
    }
}
