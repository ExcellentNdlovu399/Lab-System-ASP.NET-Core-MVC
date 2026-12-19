using LabSphere.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace LabSphere.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(
        DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Organization> Organizations =>
        Set<Organization>();

    public DbSet<Department> Departments =>
        Set<Department>();

    public DbSet<Laboratory> Laboratories =>
        Set<Laboratory>();

    public DbSet<OrganizationMember> OrganizationMembers =>
        Set<OrganizationMember>();

    public DbSet<AiConversation> AiConversations => Set<AiConversation>();

    public DbSet<OperationRecord> OperationRecords => Set<OperationRecord>();
    public DbSet<OperationEvent> OperationEvents => Set<OperationEvent>();
    public DbSet<OperationAttachment> OperationAttachments => Set<OperationAttachment>();

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(AppDbContext).Assembly);
    }
}