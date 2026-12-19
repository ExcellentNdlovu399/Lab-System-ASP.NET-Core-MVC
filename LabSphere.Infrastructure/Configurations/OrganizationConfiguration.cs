using LabSphere.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LabSphere.Infrastructure.Configurations;

public class OrganizationConfiguration
    : IEntityTypeConfiguration<Organization>
{
    public void Configure(
        EntityTypeBuilder<Organization> builder)
    {
        builder.ToTable("Organizations");

        builder.HasKey(o => o.Id);

        builder.Property(o => o.Id)
            .ValueGeneratedNever();

        builder.Property(o => o.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(o => o.Description)
            .HasMaxLength(2000);

        builder.Property(o => o.Type)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(o => o.Email)
            .HasMaxLength(256);

        builder.Property(o => o.PhoneNumber)
            .HasMaxLength(30);

        builder.Property(o => o.Website)
            .HasMaxLength(500);

        builder.Property(o => o.Country)
            .HasMaxLength(100);

        builder.Property(o => o.Address)
            .HasMaxLength(500);

        builder.Property(o => o.LogoUrl)
            .HasMaxLength(500);

        builder.Property(o => o.CreatedBy)
            .HasMaxLength(450);

        builder.Property(o => o.UpdatedBy)
            .HasMaxLength(450);

        builder.HasIndex(o => o.Name);
    }
}