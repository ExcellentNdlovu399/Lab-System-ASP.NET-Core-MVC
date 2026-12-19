using LabSphere.Application.Repositories;
using LabSphere.Domain.Entities;
using LabSphere.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace LabSphere.Infrastructure.Repositories;

public class OrganizationRepository
    : IOrganizationRepository
{
    private readonly AppDbContext _context;

    public OrganizationRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Organization?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _context.Organizations
            .SingleOrDefaultAsync(
                organization => organization.Id == id,
                cancellationToken);
    }

    public async Task<IReadOnlyList<Organization>>
        GetForUserAsync(
            string userId,
            CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException(
                "User ID is required.",
                nameof(userId));
        }

        return await _context.Organizations
            .AsNoTracking()
            .Where(organization =>
                organization.IsActive &&
                _context.OrganizationMembers.Any(member =>
                    member.OrganizationId == organization.Id &&
                    member.UserId == userId &&
                    member.IsActive))
            .OrderBy(organization => organization.Name)
            .ThenBy(organization => organization.Id)
            .ToListAsync(cancellationToken);
    }

    public void Add(Organization organization)
    {
        ArgumentNullException.ThrowIfNull(organization);

        _context.Organizations.Add(organization);
    }
}