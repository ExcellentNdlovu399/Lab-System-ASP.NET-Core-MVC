using LabSphere.Domain.Entities;

namespace LabSphere.Application.Repositories;

public interface IDepartmentRepository
    : IRepository<Department>
{
    Task<Department?> GetByNameAsync(
        Guid organizationId,
        string name,
        CancellationToken cancellationToken = default);
}