using LabSphere.Domain.Entities;
using LabSphere.Domain.Enums;
using Xunit;

namespace LabSphere.UnitTests.Entities;
public sealed class FacilityTests
{
    [Fact] public void RenameLab_NormalizesCodeAndKeepsOwnership()
    {
        var tenant = Guid.NewGuid(); var lab = new Laboratory(tenant, "Original", "LAB-1");
        var id = lab.Id; lab.Rename(" New lab ", " chem-1 ", null);
        Assert.Equal("New lab", lab.Name); Assert.Equal("CHEM-1", lab.Code);
        Assert.Equal(tenant, lab.OrganizationId); Assert.Equal(id, lab.Id);
    }
    [Fact] public void InvalidDepartmentIdentifier_IsRejected()
    {
        var lab = new Laboratory(Guid.NewGuid(), "Lab", "LAB-1");
        Assert.Throws<ArgumentException>(() => lab.Rename("Lab", "LAB-2", Guid.Empty));
    }
    [Fact] public void FacilityCapacity_CannotBeNegative()
    {
        var lab = new Laboratory(Guid.NewGuid(), "Lab", "LAB-1");
        Assert.Throws<ArgumentException>(() => lab.UpdateDetails(null, null, null, -1));
    }
    [Fact] public void DepartmentRename_RejectsBlankName()
    {
        var d = new Department(Guid.NewGuid(), "Chemistry");
        Assert.Throws<ArgumentException>(() => d.Rename(" ", null));
    }
    [Fact] public void AuditStamp_RecordsActorAndTime()
    {
        var o = new Organization("Research", OrganizationType.ResearchInstitution);
        var created = DateTimeOffset.UtcNow; o.RecordCreation("creator", created);
        o.RecordUpdate("editor", created.AddMinutes(1));
        Assert.Equal("creator", o.CreatedBy); Assert.Equal("editor", o.UpdatedBy);
        Assert.Equal(created.AddMinutes(1), o.UpdatedAt);
    }
}
