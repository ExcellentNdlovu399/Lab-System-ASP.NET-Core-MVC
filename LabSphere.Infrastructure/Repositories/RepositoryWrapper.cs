using LabSphere.Application.Repositories;
using LabSphere.Infrastructure.Data;

namespace LabSphere.Infrastructure.Repositories;

public class RepositoryWrapper : IRepositoryWrapper
{
    private readonly AppDbContext _context;

    public IOrganizationRepository Organizations { get; }

    public IDepartmentRepository Departments { get; }

    public ILaboratoryRepository Laboratories { get; }

    public IOrganizationMemberRepository OrganizationMembers
    {
        get;
    }

    public RepositoryWrapper(
        AppDbContext context,
        IOrganizationRepository organizations,
        IDepartmentRepository departments,
        ILaboratoryRepository laboratories,
        IOrganizationMemberRepository organizationMembers)
    {
        _context = context;

        Organizations = organizations;

        Departments = departments;

        Laboratories = laboratories;

        OrganizationMembers = organizationMembers;
    }

    public async Task<int> SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        return await _context.SaveChangesAsync(
            cancellationToken);
    }
}