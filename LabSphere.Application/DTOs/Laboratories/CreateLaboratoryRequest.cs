namespace LabSphere.Application.DTOs.Laboratories;

public sealed record CreateLaboratoryRequest(
    string? Name,
    string? Code,
    Guid? DepartmentId,
    string? Description,
    string? Building,
    string? RoomNumber,
    int? Capacity);