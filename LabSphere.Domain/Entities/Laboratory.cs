using LabSphere.Domain.Common;

namespace LabSphere.Domain.Entities;

public class Laboratory : TenantEntity
{
    public Guid? DepartmentId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string Code { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public string? Building { get; private set; }

    public string? RoomNumber { get; private set; }

    public int? Capacity { get; private set; }

    public bool IsActive { get; private set; } = true;

    private Laboratory()
    {
    }

    public Laboratory(
        Guid organizationId,
        string name,
        string code,
        Guid? departmentId = null)
        : base(organizationId)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException(
                "Laboratory name is required.",
                nameof(name));
        }

        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException(
                "Laboratory code is required.",
                nameof(code));
        }

        if (departmentId == Guid.Empty)
        {
            throw new ArgumentException(
                "Invalid department ID.",
                nameof(departmentId));
        }

        Name = name.Trim();
        Code = code.Trim().ToUpperInvariant();
        DepartmentId = departmentId;
    }

    public void UpdateDetails(
        string? description,
        string? building,
        string? roomNumber,
        int? capacity)
    {
        if (capacity.HasValue && capacity.Value <= 0)
        {
            throw new ArgumentException(
                "Capacity must be greater than zero.",
                nameof(capacity));
        }

        Description = description;
        Building = building;
        RoomNumber = roomNumber;
        Capacity = capacity;
    }

    public void Rename(string name, string code, Guid? departmentId)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 200)
            throw new ArgumentException("A valid laboratory name is required.", nameof(name));
        if (string.IsNullOrWhiteSpace(code) || code.Trim().Length > 50)
            throw new ArgumentException("A valid laboratory code is required.", nameof(code));
        if (departmentId == Guid.Empty)
            throw new ArgumentException("Invalid department ID.", nameof(departmentId));
        Name = name.Trim();
        Code = code.Trim().ToUpperInvariant();
        DepartmentId = departmentId;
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