using Microsoft.AspNetCore.Identity;

namespace LabSphere.Infrastructure.Identity;

public class AppUser : IdentityUser
{
    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public string? ProfileImagePath { get; set; }

    public string? JobTitle { get; set; }

    public string? Biography { get; set; }

    public string? Country { get; set; }

    public string TimeZoneId { get; set; } = "UTC";

    public string PreferredLanguage { get; set; } = "en";

    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedAt { get; set; }
        = DateTimeOffset.UtcNow;

    public DateTimeOffset? LastLoginAt { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }

    public string FullName =>
        $"{FirstName} {LastName}".Trim();
}