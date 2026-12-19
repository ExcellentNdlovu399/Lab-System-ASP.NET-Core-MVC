using LabSphere.Domain.Entities;
using LabSphere.Application.Operations;
using LabSphere.Domain.Enums;
using Xunit;
namespace LabSphere.UnitTests.Entities;
public sealed class OperationRecordTests
{
    [Fact] public void StockCannotBecomeNegative(){var r=new OperationRecord(Guid.NewGuid(),"containers","CON-01","Training stock","user"){Quantity=5m};Assert.Throws<InvalidOperationException>(()=>r.MoveStock(-6m));Assert.Equal(5m,r.Quantity);}
    [Fact] public void StockTracksDecimalMovement(){var r=new OperationRecord(Guid.NewGuid(),"containers","CON-01","Training stock","user"){Quantity=5m};r.MoveStock(-0.25m);Assert.Equal(4.75m,r.Quantity);}
    [Fact] public void CatalogueCannotBeUsedAsContainer(){var r=new OperationRecord(Guid.NewGuid(),"chemicals","CHE-01","Training chemical","user"){Quantity=5m};Assert.Throws<InvalidOperationException>(()=>r.MoveStock(-1m));}
    [Fact] public void ModuleKeysAreUnique(){Assert.Equal(Modules.All.Length,Modules.All.Select(x=>x.Key).Distinct().Count());}
    [Fact] public void ReviewAndWriteRightsAreSeparated(){var m=Modules.Find("experiments")!;Assert.True(m.CanWrite(OrganizationRole.Researcher));Assert.False(m.CanReview(OrganizationRole.Researcher));Assert.True(m.CanReview(OrganizationRole.Supervisor));Assert.False(m.CanWrite(OrganizationRole.Auditor));}
}
