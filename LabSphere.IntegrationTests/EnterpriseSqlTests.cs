using LabSphere.Application.Interfaces;
using LabSphere.Application.Services;
using LabSphere.Domain.Entities;
using LabSphere.Domain.Enums;
using LabSphere.Infrastructure.Data;
using LabSphere.Infrastructure.Repositories;
using LabSphere.Infrastructure.Services;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Xunit;
namespace LabSphere.IntegrationTests;
public sealed class LocalSqlFactAttribute : FactAttribute
{
    public LocalSqlFactAttribute(){if(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("LABSPHERE_TEST_SQL")))Skip="Set LABSPHERE_TEST_SQL to a dedicated local test SQL Server connection; creates and drops a randomly named test database.";}
}
public sealed class EnterpriseSqlTests
{
    [LocalSqlFact]
    public async Task FreshMigrationsAndTenantBoundariesAndStockAndApproval()
    {
        var connection=new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("LABSPHERE_TEST_SQL")){InitialCatalog="LabSphereTest_"+Guid.NewGuid().ToString("N"),AttachDBFilename=""};
        await using var db=new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(connection.ConnectionString).Options);
        try
        {
            await db.Database.MigrateAsync();
            var a=new Organization("Test tenant A",OrganizationType.ResearchInstitution);var b=new Organization("Test tenant B",OrganizationType.ResearchInstitution);
            db.Organizations.AddRange(a,b);db.OrganizationMembers.AddRange(new OrganizationMember(a.Id,"supervisor",OrganizationRole.Supervisor),new OrganizationMember(a.Id,"inventory",OrganizationRole.InventoryManager),new OrganizationMember(a.Id,"student",OrganizationRole.Student));
            var own=new OperationRecord(a.Id,"experiments","EXP-1","Own review","supervisor"){Status="Submitted",Outcome="Recorded results"};
            var peer=new OperationRecord(a.Id,"experiments","EXP-2","Peer review","other"){Status="Submitted",Outcome="Recorded results"};
            var foreign=new OperationRecord(b.Id,"experiments","EXP-3","Foreign record","supervisor"){Status="Submitted"};
            var stock=new OperationRecord(a.Id,"containers","CNT-1","Stock","inventory"){Status="Available",Quantity=100m,Unit="g",Threshold=5m};
            db.OperationRecords.AddRange(own,peer,foreign,stock);await db.SaveChangesAsync();
            var current=new TestUser{Id="supervisor"};var access=new TenantAccessService(current,new OrganizationMemberRepository(db));var svc=new OperationsService(db,access);
            Assert.False((await svc.Detail(b.Id,"experiments",foreign.Id,default)).IsSuccess);
            Assert.False((await svc.Export(b.Id,"experiments",default)).IsSuccess);
            Assert.False((await svc.Detail(a.Id,"experiments",foreign.Id,default)).IsSuccess);
            Assert.False((await svc.Transition(a.Id,"experiments",own.Id,"Approved","Self review",Convert.ToBase64String(own.Version),default)).IsSuccess);
            Assert.True((await svc.Transition(a.Id,"experiments",peer.Id,"Approved","Independent review",Convert.ToBase64String(peer.Version),default)).IsSuccess);
            current.Id="inventory";
            Assert.False((await svc.Export(a.Id,"experiments",default)).IsSuccess);
            Assert.True((await svc.Stock(a.Id,stock.Id,"Receipt",25m,"Test receipt",null,Convert.ToBase64String(stock.Version),default)).IsSuccess);
            Assert.Equal(125m, (await db.OperationRecords.AsNoTracking().SingleAsync(r=>r.Id==stock.Id)).Quantity!.Value);
            Assert.True(await db.OperationEvents.AnyAsync(e=>e.RecordId==stock.Id&&e.ActorId=="inventory"&&e.Balance==125m));
            current.Id="student";Assert.Empty((await svc.List(a.Id,"experiments",null,null,1,default)).Value!.Items);
            Assert.False((await svc.Detail(a.Id,"containers",stock.Id,default)).IsSuccess);
            Assert.Empty(await db.AiConversations.ToListAsync());
        }
        finally{await db.Database.EnsureDeletedAsync();}
    }
    private sealed class TestUser:ICurrentUserService{public string? Id{get;set;}public Task<string?> GetActiveUserIdAsync(CancellationToken cancellationToken=default)=>Task.FromResult(Id);}
}
