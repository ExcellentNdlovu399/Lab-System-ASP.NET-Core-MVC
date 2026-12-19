using LabSphere.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace LabSphere.Infrastructure.Data;

public class AppIdentityDbContext
    : IdentityDbContext<AppUser>
{
    public AppIdentityDbContext(
        DbContextOptions<AppIdentityDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<AppUser>(entity =>
        {
            entity.Property(u => u.FirstName)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(u => u.LastName)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(u => u.ProfileImagePath)
                .HasMaxLength(500);

            entity.Property(u => u.JobTitle)
                .HasMaxLength(150);

            entity.Property(u => u.Biography)
                .HasMaxLength(2000);

            entity.Property(u => u.Country)
                .HasMaxLength(100);

            entity.Property(u => u.TimeZoneId)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(u => u.PreferredLanguage)
                .IsRequired()
                .HasMaxLength(10);

            entity.Ignore(u => u.FullName);
        });
    }
}