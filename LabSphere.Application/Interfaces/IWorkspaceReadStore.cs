using LabSphere.Application.DTOs.Workspaces;
using LabSphere.Domain.Enums;

namespace LabSphere.Application.Interfaces;

// Implemented by Infrastructure. Call only after the application service authorizes the tenant.
public interface IWorkspaceReadStore
{
    Task<WorkspaceOverview> OverviewAsync(Guid organizationId, OrganizationRole role, CancellationToken ct);
    Task<LaboratoryPage> LaboratoriesAsync(Guid organizationId, string search, string status, Guid? departmentId, int page, CancellationToken ct);
    Task<DepartmentPage> DepartmentsAsync(Guid organizationId, string search, int page, CancellationToken ct);
    Task<IReadOnlyList<DepartmentItem>> DepartmentOptionsAsync(Guid organizationId, CancellationToken ct);
    Task<MemberPage> MembersAsync(Guid organizationId, int page, CancellationToken ct);
}
