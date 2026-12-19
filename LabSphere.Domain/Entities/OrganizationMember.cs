using LabSphere.Domain.Common;
using LabSphere.Domain.Enums;

namespace LabSphere.Domain.Entities;

public class OrganizationMember : TenantEntity
{
    public string UserId { get; private set; } = string.Empty;

    public OrganizationRole Role { get; private set; }

    public DateTimeOffset JoinedAt { get; private set; }
        = DateTimeOffset.UtcNow;

    public bool IsActive { get; private set; } = true;

    private OrganizationMember()
    {
    }

    public OrganizationMember(
        Guid organizationId,
        string userId,
        OrganizationRole role)
        : base(organizationId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException(
                "User ID is required.",
                nameof(userId));
        }

        if (!Enum.IsDefined(role))
        {
            throw new ArgumentException(
                "Invalid organization role.",
                nameof(role));
        }

        UserId = userId;
        Role = role;
    }

    public void ChangeRole(OrganizationRole role)
    {
        if (!Enum.IsDefined(role))
        {
            throw new ArgumentException(
                "Invalid organization role.",
                nameof(role));
        }

        Role = role;
    }

    public void Activate()
    {
        IsActive = true;
    }

    public void Deactivate()
    {
        IsActive = false;
    }
}