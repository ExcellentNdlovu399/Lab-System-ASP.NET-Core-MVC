using LabSphere.Domain.Enums;
using LabSphere.Application.DTOs.Laboratories;

namespace LabSphere.Application.DTOs.Workspaces;

public sealed record DepartmentItem(Guid Id, string Name, string? Description, bool IsActive, int LaboratoryCount);
public sealed record MemberItem(Guid Id, string UserId, OrganizationRole Role, bool IsActive, DateTimeOffset JoinedAt);
public sealed record WorkspaceOverview(Guid Id, string Name, OrganizationType Type, string? Country,
    OrganizationRole Role, int Departments, int Laboratories, int ActiveLaboratories, int Members, int TotalCapacity,
    IReadOnlyList<LaboratoryDto> RecentLaboratories, IReadOnlyList<DepartmentItem> DepartmentSummary)
{
    public bool CanManage => Role is OrganizationRole.OrganizationAdmin or OrganizationRole.LabManager;
    public bool CanManageMembers => Role == OrganizationRole.OrganizationAdmin;
}
public sealed record LaboratoryPage(IReadOnlyList<LaboratoryDto> Items, int Total, int Page, int PageSize, string Search, string Status, Guid? DepartmentId);
public sealed record DepartmentPage(IReadOnlyList<DepartmentItem> Items, int Total, int Page, int PageSize, string Search);
public sealed record MemberPage(IReadOnlyList<MemberItem> Items, int Total, int Page, int PageSize);
