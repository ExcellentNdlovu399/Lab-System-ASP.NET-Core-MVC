namespace LabSphere.Domain.Common;

public abstract class TenantEntity : BaseEntity
{
    public Guid OrganizationId { get; private set; }

    protected TenantEntity()
    {
    }

    protected TenantEntity(Guid organizationId)
    {
        if (organizationId == Guid.Empty)
        {
            throw new ArgumentException(
                "Organization ID is required.",
                nameof(organizationId));
        }

        OrganizationId = organizationId;
    }
}