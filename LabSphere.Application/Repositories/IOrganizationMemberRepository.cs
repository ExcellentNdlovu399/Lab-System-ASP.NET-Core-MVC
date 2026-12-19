using LabSphere.Domain.Entities;

namespace LabSphere.Application.Repositories;

public interface IOrganizationMemberRepository
    : IRepository<OrganizationMember>
{
    Task<OrganizationMember?> GetByUserIdAsync(
        Guid organizationId,
        string userId,
        CancellationToken cancellationToken = default);

    Task<bool> IsActiveMemberAsync(
        Guid organizationId,
        string userId,
        CancellationToken cancellationToken = default);
}