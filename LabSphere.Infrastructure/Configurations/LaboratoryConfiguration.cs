using LabSphere.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LabSphere.Infrastructure.Configurations;

public class LaboratoryConfiguration
    : IEntityTypeConfiguration<Laboratory>
{
    public void Configure(
        EntityTypeBuilder<Laboratory> builder)
    {
        builder.ToTable("Laboratories");

        builder.HasKey(l => l.Id);

        builder.Property(l => l.Id)
            .ValueGeneratedNever();

        builder.Property(l => l.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(l => l.Code)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(l => l.Description)
            .HasMaxLength(2000);

        builder.Property(l => l.Building)
            .HasMaxLength(150);

        builder.Property(l => l.RoomNumber)
            .HasMaxLength(50);

        builder.Property(l => l.CreatedBy)
            .HasMaxLength(450);

        builder.Property(l => l.UpdatedBy)
            .HasMaxLength(450);

        builder.HasOne<Organization>()
            .WithMany()
            .HasForeignKey(l => l.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Department>()
            .WithMany()
            .HasForeignKey(l => new
            {
                l.OrganizationId,
                l.DepartmentId
            })
            .HasPrincipalKey(d => new
            {
                d.OrganizationId,
                d.Id
            })
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(l => new
        {
            l.OrganizationId,
            l.Code
        })
        .IsUnique();
    }
}