using LabSphere.Application.Repositories;
using LabSphere.Domain.Entities;
using LabSphere.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace LabSphere.Infrastructure.Repositories;

public class LaboratoryRepository
    : Repository<Laboratory>,
      ILaboratoryRepository
{
    public LaboratoryRepository(AppDbContext context)
        : base(context)
    {
    }

    public async Task<Laboratory?> GetByCodeAsync(
        Guid organizationId,
        string code,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException(
                "Laboratory code is required.",
                nameof(code));
        }

        string normalizedCode =
            code.Trim().ToUpperInvariant();

        return await ForOrganization(organizationId)
            .SingleOrDefaultAsync(
                laboratory =>
                    laboratory.Code == normalizedCode,
                cancellationToken);
    }

    public async Task<IReadOnlyList<Laboratory>>
        GetByDepartmentAsync(
            Guid organizationId,
            Guid departmentId,
            CancellationToken cancellationToken = default)
    {
        return await ForOrganization(organizationId)
            .AsNoTracking()
            .Where(laboratory =>
                laboratory.DepartmentId == departmentId)
            .OrderBy(laboratory => laboratory.Name)
            .ThenBy(laboratory => laboratory.Id)
            .ToListAsync(cancellationToken);
    }
}