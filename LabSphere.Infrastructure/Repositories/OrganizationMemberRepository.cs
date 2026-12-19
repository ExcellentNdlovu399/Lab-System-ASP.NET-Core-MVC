using LabSphere.Application.Repositories;
using LabSphere.Domain.Entities;
using LabSphere.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace LabSphere.Infrastructure.Repositories;

public class OrganizationMemberRepository
    : Repository<OrganizationMember>,
      IOrganizationMemberRepository
{
    public OrganizationMemberRepository(
        AppDbContext context)
        : base(context)
    {
    }

    public async Task<OrganizationMember?> GetByUserIdAsync(
        Guid organizationId,
        string userId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException(
                "User ID is required.",
                nameof(userId));
        }

        return await ForOrganization(organizationId)
            .AsNoTracking()
            .SingleOrDefaultAsync(
                member => member.UserId == userId,
                cancellationToken);
    }

    public async Task<bool> IsActiveMemberAsync(
        Guid organizationId,
        string userId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return false;
        }

        return await ForOrganization(organizationId)
            .AnyAsync(
                member =>
                    member.UserId == userId &&
                    member.IsActive &&
                    Context.Organizations.Any(organization =>
                        organization.Id == member.OrganizationId &&
                        organization.IsActive),
                cancellationToken);
    }
}