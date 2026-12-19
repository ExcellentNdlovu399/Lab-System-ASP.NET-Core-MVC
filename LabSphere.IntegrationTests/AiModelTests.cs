using LabSphere.Domain.Entities;
using LabSphere.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Xunit;
namespace LabSphere.IntegrationTests;
public sealed class AiModelTests
{
    [Fact]
    public void ConversationModelHasTenantOwnershipAndConcurrency()
    {
        using var db=new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer("Server=localhost;Database=LabSphereModelTest;Trusted_Connection=True;Encrypt=True;").Options);
        var m=db.Model.FindEntityType(typeof(AiConversation))!;
        Assert.True(m.FindProperty(nameof(AiConversation.Version))!.IsConcurrencyToken);
        Assert.Contains(m.GetIndexes(),i=>i.Properties.Select(p=>p.Name).SequenceEqual(new[]{"OrganizationId","UserId"}));
        Assert.Contains(m.GetForeignKeys(),k=>k.PrincipalEntityType.ClrType==typeof(Organization)&&k.Properties.Single().Name=="OrganizationId");
    }
}
