using LabSphere.Domain.Common;

namespace LabSphere.Domain.Entities;

// A private, tenant-scoped conversation. Optimistic concurrency prevents lost turns.
public sealed class AiConversation : TenantEntity
{
    private AiConversation() { }
    public AiConversation(Guid organizationId, string userId, string title) : base(organizationId)
    {
        if (string.IsNullOrWhiteSpace(userId)) throw new ArgumentException("User required.", nameof(userId));
        UserId = userId;
        Title = title.Length > 100 ? title[..100] : title;
    }
    public string UserId { get; private set; } = "";
    public string Title { get; private set; } = "";
    public string TurnsJson { get; private set; } = "[]";
    public byte[] Version { get; private set; } = [];
    public void SaveTurns(string json) => TurnsJson = json;
}
