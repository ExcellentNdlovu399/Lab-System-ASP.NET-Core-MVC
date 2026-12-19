using LabSphere.Domain.Entities;
using LabSphere.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Xunit;
namespace LabSphere.IntegrationTests;
public sealed class OperationsModelTests
{
    [Fact]
    public void NewOperationalModelHasTenantScopedForeignKeysAndConcurrencyToken()
    {
        using var db=new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer("Server=localhost;Database=LabSphereModelTest;Trusted_Connection=True;Encrypt=True;").Options);
        var model=db.Model.FindEntityType(typeof(OperationRecord))!;
        Assert.True(model.FindProperty(nameof(OperationRecord.Version))!.IsConcurrencyToken);
        Assert.Contains(model.GetForeignKeys(),k=>k.PrincipalEntityType.ClrType==typeof(Laboratory)&&k.Properties.Select(p=>p.Name).SequenceEqual(new[]{"OrganizationId","LaboratoryId"}));
        Assert.Contains(model.GetForeignKeys(),k=>k.PrincipalEntityType.ClrType==typeof(OperationRecord)&&k.Properties.Select(p=>p.Name).SequenceEqual(new[]{"OrganizationId","RelatedId"}));
        Assert.Contains(model.GetIndexes(),i=>i.IsUnique&&i.Properties.Select(p=>p.Name).SequenceEqual(new[]{"OrganizationId","Kind","Code"}));
        foreach(var t in new[]{typeof(OperationEvent),typeof(OperationAttachment)})
        {
            var entity=db.Model.FindEntityType(t)!;
            Assert.Contains(entity.GetForeignKeys(),k=>k.PrincipalEntityType.ClrType==typeof(OperationRecord)&&k.Properties.Select(p=>p.Name).SequenceEqual(new[]{"OrganizationId","RecordId"}));
        }
    }
}
