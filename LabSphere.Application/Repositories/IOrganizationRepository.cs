using LabSphere.Domain.Entities;

namespace LabSphere.Application.Repositories;

public interface IOrganizationRepository
{
    Task<Organization?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Organization>> GetForUserAsync(
        string userId,
        CancellationToken cancellationToken = default);

    void Add(Organization organization);
}