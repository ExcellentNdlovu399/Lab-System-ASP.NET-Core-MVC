using LabSphere.Domain.Common;
using LabSphere.Domain.Enums;

namespace LabSphere.Domain.Entities;

public class Organization : BaseEntity
{
    public string Name { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public OrganizationType Type { get; private set; }

    public string? Email { get; private set; }

    public string? PhoneNumber { get; private set; }

    public string? Website { get; private set; }

    public string? Country { get; private set; }

    public string? Address { get; private set; }

    public string? LogoUrl { get; private set; }

    public bool IsActive { get; private set; } = true;

    private Organization()
    {
    }

    public Organization(string name, OrganizationType type)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException(
                "Organization name is required.",
                nameof(name));
        }

        if (!Enum.IsDefined(type))
        {
            throw new ArgumentException(
                "Invalid organization type.",
                nameof(type));
        }

        Name = name.Trim();
        Type = type;
    }

    public void UpdateDetails(
        string? description,
        string? email,
        string? phoneNumber,
        string? website,
        string? country,
        string? address)
    {
        Description = description;
        Email = email;
        PhoneNumber = phoneNumber;
        Website = website;
        Country = country;
        Address = address;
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