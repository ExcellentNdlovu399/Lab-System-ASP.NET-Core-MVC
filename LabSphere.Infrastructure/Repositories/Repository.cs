using LabSphere.Application.Repositories;
using LabSphere.Domain.Common;
using LabSphere.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace LabSphere.Infrastructure.Repositories;

public abstract class Repository<T> : IRepository<T>
    where T : TenantEntity
{
    protected readonly AppDbContext Context;

    protected readonly DbSet<T> DbSet;

    protected Repository(AppDbContext context)
    {
        Context = context;
        DbSet = context.Set<T>();
    }

    protected IQueryable<T> ForOrganization(
        Guid organizationId)
    {
        if (organizationId == Guid.Empty)
        {
            throw new ArgumentException(
                "Organization ID is required.",
                nameof(organizationId));
        }

        return DbSet.Where(entity =>
            entity.OrganizationId == organizationId);
    }

    public async Task<T?> GetByIdAsync(
        Guid organizationId,
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await ForOrganization(organizationId)
            .SingleOrDefaultAsync(
                entity => entity.Id == id,
                cancellationToken);
    }

    public async Task<IReadOnlyList<T>> GetPageAsync(
        Guid organizationId,
        int skip = 0,
        int take = 50,
        CancellationToken cancellationToken = default)
    {
        if (skip < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(skip));
        }

        if (take < 1 || take > 100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(take),
                "Page size must be between 1 and 100.");
        }

        return await ForOrganization(organizationId)
            .AsNoTracking()
            .OrderBy(entity => entity.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public void Add(Guid organizationId, T entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        if (organizationId == Guid.Empty ||
            entity.OrganizationId != organizationId)
        {
            throw new InvalidOperationException(
                "The entity does not belong to the specified organization.");
        }

        DbSet.Add(entity);
    }
}