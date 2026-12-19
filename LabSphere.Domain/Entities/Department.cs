using LabSphere.Domain.Common;

namespace LabSphere.Domain.Entities;

public class Department : TenantEntity
{
    public string Name { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public bool IsActive { get; private set; } = true;

    private Department()
    {
    }

    public Department(
        Guid organizationId,
        string name,
        string? description = null)
        : base(organizationId)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException(
                "Department name is required.",
                nameof(name));
        }

        Name = name.Trim();
        Description = description;
    }

    public void Rename(string name, string? description)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 150)
            throw new ArgumentException("A valid department name is required.", nameof(name));
        if (description?.Length > 1000)
            throw new ArgumentException("Description is too long.", nameof(description));
        Name = name.Trim();
        Description = description?.Trim();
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