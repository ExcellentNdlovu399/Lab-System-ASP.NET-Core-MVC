using LabSphere.Application.Common;
using LabSphere.Domain.Entities;

namespace LabSphere.Application.Interfaces;

public interface ITenantAccessService
{
    Task<Result<OrganizationMember>> CheckAccessAsync(
        Guid organizationId,
        bool requireManagement = false,
        CancellationToken cancellationToken = default);
}