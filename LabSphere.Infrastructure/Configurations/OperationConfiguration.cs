using LabSphere.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace LabSphere.Infrastructure.Configurations;
public sealed class OperationConfiguration : IEntityTypeConfiguration<OperationRecord>, IEntityTypeConfiguration<OperationEvent>, IEntityTypeConfiguration<OperationAttachment>
{
    public void Configure(EntityTypeBuilder<OperationRecord> b)
    {
        b.ToTable("OperationRecords"); b.HasKey(x=>x.Id); b.Property(x=>x.Id).ValueGeneratedNever();
        b.HasAlternateKey(x=>new {x.OrganizationId,x.Id});
        b.Property(x=>x.Kind).HasMaxLength(40); b.Property(x=>x.Code).HasMaxLength(80); b.Property(x=>x.Title).HasMaxLength(200);
        b.Property(x=>x.OwnerId).HasMaxLength(450); b.Property(x=>x.Status).HasMaxLength(40);
        b.Property(x=>x.Reference).HasMaxLength(300); b.Property(x=>x.Specification).HasMaxLength(300); b.Property(x=>x.Location).HasMaxLength(300);
        b.Property(x=>x.Notes).HasMaxLength(12000); b.Property(x=>x.Outcome).HasMaxLength(12000); b.Property(x=>x.Unit).HasMaxLength(30);
        b.Property(x=>x.Quantity).HasPrecision(18,6); b.Property(x=>x.Threshold).HasPrecision(18,6); b.Property(x=>x.Version).IsRowVersion();
        b.Property(x=>x.CreatedBy).HasMaxLength(450); b.Property(x=>x.UpdatedBy).HasMaxLength(450);
        b.HasIndex(x=>new{x.OrganizationId,x.Kind,x.Code}).IsUnique(); b.HasIndex(x=>new{x.OrganizationId,x.Kind,x.Status});
        b.HasOne<Organization>().WithMany().HasForeignKey(x=>x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Laboratory>().WithMany().HasForeignKey(x=>new{x.OrganizationId,x.LaboratoryId}).HasPrincipalKey(x=>new{x.OrganizationId,x.Id}).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<OperationRecord>().WithMany().HasForeignKey(x=>new{x.OrganizationId,x.RelatedId}).HasPrincipalKey(x=>new{x.OrganizationId,x.Id}).OnDelete(DeleteBehavior.Restrict);
    }
    public void Configure(EntityTypeBuilder<OperationEvent> b)
    {
        b.ToTable("OperationEvents"); b.HasKey(x=>x.Id); b.Property(x=>x.Id).ValueGeneratedNever(); b.Property(x=>x.ActorId).HasMaxLength(450); b.Property(x=>x.Action).HasMaxLength(80); b.Property(x=>x.Note).HasMaxLength(2000);
        b.Property(x=>x.Delta).HasPrecision(18,6); b.Property(x=>x.Balance).HasPrecision(18,6); b.Property(x=>x.CreatedBy).HasMaxLength(450); b.Property(x=>x.UpdatedBy).HasMaxLength(450);
        b.HasOne<OperationRecord>().WithMany().HasForeignKey(x=>new{x.OrganizationId,x.RecordId}).HasPrincipalKey(x=>new{x.OrganizationId,x.Id}).OnDelete(DeleteBehavior.Restrict);
    }
    public void Configure(EntityTypeBuilder<OperationAttachment> b)
    {
        b.ToTable("OperationAttachments"); b.HasKey(x=>x.Id); b.Property(x=>x.Id).ValueGeneratedNever(); b.Property(x=>x.FileName).HasMaxLength(200); b.Property(x=>x.CreatedBy).HasMaxLength(450); b.Property(x=>x.UpdatedBy).HasMaxLength(450);
        b.HasOne<OperationRecord>().WithMany().HasForeignKey(x=>new{x.OrganizationId,x.RecordId}).HasPrincipalKey(x=>new{x.OrganizationId,x.Id}).OnDelete(DeleteBehavior.Restrict);
    }
}
