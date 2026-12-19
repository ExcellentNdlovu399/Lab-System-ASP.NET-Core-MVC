using LabSphere.Domain.Entities;
using LabSphere.Infrastructure.Data;
using LabSphere.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace LabSphere.IntegrationTests;
// Model integration checks: these build the SQL Server mapping without connecting to a database.
public sealed class DatabaseModelTests
{
    private const string Connection = "Server=localhost;Database=LabSphereModelTest;Trusted_Connection=True;Encrypt=True;";
    [Fact] public void LaboratoryDepartmentRelationship_UsesTenantCompositeKey()
    {
        using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(Connection).Options);
        var laboratory = db.Model.FindEntityType(typeof(Laboratory))!;
        var relationship = Assert.Single(laboratory.GetForeignKeys().Where(k => k.PrincipalEntityType.ClrType == typeof(Department)));
        Assert.Equal(new[] { "OrganizationId", "DepartmentId" }, relationship.Properties.Select(p => p.Name).ToArray());
        Assert.Equal(new[] { "OrganizationId", "Id" }, relationship.PrincipalKey.Properties.Select(p => p.Name).ToArray());
        Assert.False(relationship.IsRequired);
        Assert.Contains(laboratory.GetIndexes(), index => index.IsUnique && index.Properties.Select(p => p.Name).SequenceEqual(new[] { "OrganizationId", "Code" }));
    }
    [Fact] public void IdentityModel_MapsCustomUserWithoutLaboratoryEntities()
    {
        using var db = new AppIdentityDbContext(new DbContextOptionsBuilder<AppIdentityDbContext>().UseSqlServer(Connection).Options);
        var user = db.Model.FindEntityType(typeof(AppUser))!;
        Assert.NotNull(user.FindProperty(nameof(AppUser.IsActive)));
        Assert.Null(db.Model.FindEntityType(typeof(Organization)));
        Assert.Null(user.FindProperty(nameof(AppUser.FullName)));
    }
}
