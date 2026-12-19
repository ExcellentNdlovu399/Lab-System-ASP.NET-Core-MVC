using System.ComponentModel.DataAnnotations;
using LabSphere.Application.Common;
using LabSphere.Domain.Entities;
using LabSphere.Domain.Enums;
namespace LabSphere.Application.Operations;
public sealed class OperationForm
{
    public Guid? Id { get; set; }
    [Required, StringLength(200)] public string Title { get; set; } = "";
    [Required, StringLength(80)] public string Code { get; set; } = "";
    public Guid? LaboratoryId { get; set; }
    public Guid? RelatedId { get; set; }
    [StringLength(300)] public string? Reference { get; set; }
    [StringLength(300)] public string? Specification { get; set; }
    [StringLength(300)] public string? Location { get; set; }
    [StringLength(12000)] public string? Notes { get; set; }
    [StringLength(12000)] public string? Outcome { get; set; }
    [StringLength(30)] public string? Unit { get; set; }
    [Range(typeof(decimal), "0", "999999999", ErrorMessage="Enter a non-negative quantity no greater than 999999999.")] public decimal? Quantity { get; set; }
    [Range(typeof(decimal), "0", "999999999")] public decimal? Threshold { get; set; }
    public DateTime? DueAt { get; set; }
    public DateTime? EndAt { get; set; }
    public string? Version { get; set; }
}
public sealed record Option(Guid Id,string Name);
public sealed record FileInfoDto(Guid Id,string Name,DateTimeOffset CreatedAt);
public sealed record DocumentBytes(string Name,byte[] Data);
public sealed record RecordPage(Module Module, IReadOnlyList<OperationRecord> Items, int Total,int Page,string Search,string Status, bool CanWrite, IReadOnlyDictionary<Guid,string> Laboratories);
public sealed record RecordDetail(Module Module, OperationRecord Record, string? Laboratory,string? Related, bool CanEdit,bool CanStock,bool CanAdjustStock, IReadOnlyList<string> Transitions, IReadOnlyList<OperationEvent> History, IReadOnlyList<FileInfoDto> Files);
public sealed record EditorModel(Module Module, OperationForm Form, IReadOnlyList<Option> Labs,IReadOnlyList<Option> Related);
public sealed record ModuleCount(string Key,string Name,int Total);
public sealed record AlertItem(Guid Id,string Kind,string Code,string Title,string Reason,DateTimeOffset? DueAt);
public sealed record OperationsOverview(IReadOnlyList<ModuleCount> Counts,IReadOnlyList<AlertItem> Alerts,IReadOnlyList<OperationRecord> Recent);
public interface IOperations
{
    Task<Result<RecordPage>> List(Guid org,string kind,string? search,string? status,int page,CancellationToken ct);
    Task<Result<RecordDetail>> Detail(Guid org,string kind,Guid id,CancellationToken ct);
    Task<Result<EditorModel>> Editor(Guid org,string kind,Guid? id,CancellationToken ct);
    Task<Result<OperationRecord>> Save(Guid org,string kind,OperationForm form,CancellationToken ct);
    Task<Result<OperationRecord>> Transition(Guid org,string kind,Guid id,string next,string? note,string? version,CancellationToken ct);
    Task<Result<OperationRecord>> Stock(Guid org,Guid id,string type,decimal amount,string note,string? experimentCode,string? version,CancellationToken ct);
    Task<Result<OperationRecord>> Attach(Guid org,string kind,Guid id,string name,byte[] data,CancellationToken ct);
    Task<Result<DocumentBytes>> Download(Guid org,string kind,Guid id,Guid file,CancellationToken ct);
    Task<Result<OperationsOverview>> Overview(Guid org,CancellationToken ct);
    Task<Result<IReadOnlyList<OperationRecord>>> Export(Guid org,string kind,CancellationToken ct);
}
