using System.ComponentModel.DataAnnotations;
using LabSphere.Application.DTOs.Workspaces;
using LabSphere.Application.DTOs.Laboratories;
using LabSphere.Application.DTOs.Organizations;
using LabSphere.Domain.Enums;
namespace LabSphere.Web.ViewModels;
public sealed class OrganizationForm
{
    [Required, StringLength(200)] public string Name { get; set; } = "";
    [EnumDataType(typeof(OrganizationType))] public OrganizationType Type { get; set; } = OrganizationType.ResearchInstitution;
    [StringLength(100)] public string? Country { get; set; }
}
public sealed class LaboratoryForm
{
    public Guid? LabId { get; set; }
    [Required, StringLength(200)] public string Name { get; set; } = "";
    [Required, StringLength(50)] public string Code { get; set; } = "";
    public Guid? DepartmentId { get; set; }
    [StringLength(2000)] public string? Description { get; set; }
    [StringLength(150)] public string? Building { get; set; }
    [StringLength(50)] public string? RoomNumber { get; set; }
    [Range(1, int.MaxValue)] public int? Capacity { get; set; }
    public CreateLaboratoryRequest ToRequest() => new(Name, Code, DepartmentId, Description, Building, RoomNumber, Capacity);
}
public sealed class DepartmentForm
{
    public Guid? DepartmentId { get; set; }
    [Required, StringLength(150)] public string Name { get; set; } = "";
    [StringLength(1000)] public string? Description { get; set; }
}
public sealed class MemberForm
{
    [Required, EmailAddress, StringLength(256)] public string Email { get; set; } = "";
    [EnumDataType(typeof(OrganizationRole))] public OrganizationRole Role { get; set; } = OrganizationRole.Researcher;
}
public sealed record MemberDisplay(MemberItem Member, string Name, string Email, bool Verified);
public sealed record MembersModel(MemberPage Page, IReadOnlyList<MemberDisplay> Items);
