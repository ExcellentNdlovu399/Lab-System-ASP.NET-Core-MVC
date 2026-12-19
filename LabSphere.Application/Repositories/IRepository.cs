using LabSphere.Domain.Common;

namespace LabSphere.Application.Repositories;

public interface IRepository<T> where T : TenantEntity
{
    Task<T?> GetByIdAsync(
        Guid organizationId,
        Guid id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<T>> GetPageAsync(
        Guid organizationId,
        int skip = 0,
        int take = 50,
        CancellationToken cancellationToken = default);

    void Add(Guid organizationId, T entity);
}