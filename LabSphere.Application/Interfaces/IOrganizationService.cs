using LabSphere.Application.Common;
using LabSphere.Application.DTOs.Organizations;

namespace LabSphere.Application.Interfaces;

public interface IOrganizationService
{
    Task<Result<IReadOnlyList<OrganizationDto>>>
        GetMyOrganizationsAsync(
            CancellationToken cancellationToken = default);
}