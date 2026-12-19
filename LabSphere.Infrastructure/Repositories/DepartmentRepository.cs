using LabSphere.Application.Repositories;
using LabSphere.Domain.Entities;
using LabSphere.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace LabSphere.Infrastructure.Repositories;

public class DepartmentRepository
    : Repository<Department>,
      IDepartmentRepository
{
    public DepartmentRepository(AppDbContext context)
        : base(context)
    {
    }

    public async Task<Department?> GetByNameAsync(
        Guid organizationId,
        string name,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException(
                "Department name is required.",
                nameof(name));
        }

        return await ForOrganization(organizationId)
            .SingleOrDefaultAsync(
                department => department.Name == name.Trim(),
                cancellationToken);
    }
}