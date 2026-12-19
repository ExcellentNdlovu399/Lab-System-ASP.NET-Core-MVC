using LabSphere.Domain.Enums;

namespace LabSphere.Application.DTOs.Organizations;

public sealed record OrganizationDto(
    Guid Id,
    string Name,
    OrganizationType Type,
    string? Country,
    string? LogoUrl,
    bool IsActive);