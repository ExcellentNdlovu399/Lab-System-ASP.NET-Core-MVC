using LabSphere.Domain.Entities;

namespace LabSphere.Application.Repositories;

public interface ILaboratoryRepository
    : IRepository<Laboratory>
{
    Task<Laboratory?> GetByCodeAsync(
        Guid organizationId,
        string code,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Laboratory>> GetByDepartmentAsync(
        Guid organizationId,
        Guid departmentId,
        CancellationToken cancellationToken = default);
}