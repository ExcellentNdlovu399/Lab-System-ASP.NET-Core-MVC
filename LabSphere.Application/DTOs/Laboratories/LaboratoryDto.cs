namespace LabSphere.Application.DTOs.Laboratories;

public sealed record LaboratoryDto(
    Guid Id,
    Guid OrganizationId,
    Guid? DepartmentId,
    string Name,
    string Code,
    string? Description,
    string? Building,
    string? RoomNumber,
    int? Capacity,
    bool IsActive,
    DateTimeOffset CreatedAt);