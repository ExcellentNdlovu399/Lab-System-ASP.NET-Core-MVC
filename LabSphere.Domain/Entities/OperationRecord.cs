using LabSphere.Domain.Common;

namespace LabSphere.Domain.Entities;

// Separate records by operational kind; related records remain in the same tenant.
public sealed class OperationRecord : TenantEntity
{
    private OperationRecord() { }
    public OperationRecord(Guid org, string kind, string code, string title, string owner) : base(org)
    { Kind = kind; Code = code; Title = title; OwnerId = owner; }
    public string Kind { get; private set; } = "";
    public string Code { get; private set; } = "";
    public string Title { get; set; } = "";
    public string OwnerId { get; private set; } = "";
    public Guid? LaboratoryId { get; set; }
    public Guid? RelatedId { get; set; }
    public string? Reference { get; set; }
    public string? Specification { get; set; }
    public string? Location { get; set; }
    public string? Notes { get; set; }
    public string? Outcome { get; set; }
    public string? Unit { get; set; }
    public decimal? Quantity { get; set; }
    public decimal? Threshold { get; set; }
    public DateTimeOffset? DueAt { get; set; }
    public DateTimeOffset? EndAt { get; set; }
    public string Status { get; set; } = "";
    public byte[] Version { get; private set; } = [];
    public void MoveStock(decimal delta)
    {
        if (Kind != "containers" || Quantity is null || delta == 0 || Quantity.Value + delta < 0 || Quantity.Value + delta > 999999999m)
            throw new InvalidOperationException("Invalid stock movement or insufficient quantity.");
        Quantity += delta;
    }
}
public sealed class OperationEvent : TenantEntity
{
    private OperationEvent() { }
    public OperationEvent(Guid org, Guid record, string actor, string action, string note, decimal? delta = null, decimal? balance = null, string? snapshot = null) : base(org)
    { RecordId = record; ActorId = actor; Action = action; Note = note; Delta = delta; Balance = balance; Snapshot = snapshot; }
    public Guid RecordId { get; private set; }
    public string ActorId { get; private set; } = "";
    public string Action { get; private set; } = "";
    public string Note { get; private set; } = "";
    public string? Snapshot { get; private set; }
    public decimal? Delta { get; private set; }
    public decimal? Balance { get; private set; }
}
public sealed class OperationAttachment : TenantEntity
{
    private OperationAttachment() { }
    public OperationAttachment(Guid org, Guid record, string name, byte[] data) : base(org)
    { RecordId = record; FileName = name; Data = data; }
    public Guid RecordId { get; private set; }
    public string FileName { get; private set; } = "";
    public byte[] Data { get; private set; } = [];
}
