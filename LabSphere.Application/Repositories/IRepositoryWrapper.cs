namespace LabSphere.Application.Repositories;

public interface IRepositoryWrapper
{
    IOrganizationRepository Organizations { get; }

    IDepartmentRepository Departments { get; }

    ILaboratoryRepository Laboratories { get; }

    IOrganizationMemberRepository OrganizationMembers
    {
        get;
    }

    Task<int> SaveChangesAsync(
        CancellationToken cancellationToken = default);
}