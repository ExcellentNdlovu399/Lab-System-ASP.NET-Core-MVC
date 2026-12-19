using LabSphere.Domain.Entities;
using LabSphere.Domain.Enums;
using Xunit;

namespace LabSphere.UnitTests.Entities;

public class OrganizationTests
{
    [Fact]
    public void Constructor_ValidName_CreatesOrganization()
    {
        // Arrange
        string name = "University of the Free State";

        // Act
        var organization = new Organization(
            name,
            OrganizationType.University);

        // Assert
        Assert.Equal(name, organization.Name);
        Assert.True(organization.IsActive);
        Assert.NotEqual(Guid.Empty, organization.Id);
    }

    [Fact]
    public void Constructor_EmptyName_ThrowsException()
    {
        Assert.Throws<ArgumentException>(() =>
            new Organization(
                "",
                OrganizationType.University));
    }

    [Fact]
    public void Deactivate_SetsOrganizationAsInactive()
    {
        var organization = new Organization(
            "Test Organization",
            OrganizationType.ResearchInstitution);

        organization.Deactivate();

        Assert.False(organization.IsActive);
    }
}