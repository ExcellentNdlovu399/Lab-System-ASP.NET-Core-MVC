namespace LabSphere.Domain.Common;

public abstract class BaseEntity
{
    public Guid Id { get; private set; } = Guid.NewGuid();

    public DateTimeOffset CreatedAt { get; private set; }
        = DateTimeOffset.UtcNow;

    public DateTimeOffset? UpdatedAt { get; private set; }

    public string? CreatedBy { get; private set; }

    public string? UpdatedBy { get; private set; }

    public void RecordCreation(string? userId, DateTimeOffset now)
    {
        CreatedBy ??= userId;
        CreatedAt = now;
    }

    public void RecordUpdate(string? userId, DateTimeOffset now)
    {
        UpdatedBy = userId;
        UpdatedAt = now;
    }
}