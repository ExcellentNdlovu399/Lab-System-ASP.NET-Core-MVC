using LabSphere.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;

namespace LabSphere.Infrastructure.Seed;

public static class SeedIdentityData
{
    public static async Task<string> InitializeAsync(
        UserManager<AppUser> userManager,
        RoleManager<IdentityRole> roleManager,
        IConfiguration configuration)
    {
        // Step 1: Retrieve administrator settings.

        var email = configuration["SeedSettings:AdminEmail"];

        var password =
            configuration["SeedSettings:AdminPassword"];

        var firstName =
            configuration["SeedSettings:AdminFirstName"]
            ?? "System";

        var lastName =
            configuration["SeedSettings:AdminLastName"]
            ?? "Administrator";

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password) ||
            password == "REPLACE_WITH_YOUR_OWN_STRONG_PASSWORD")
        {
            throw new InvalidOperationException(
                "Configure administrator credentials in User Secrets.");
        }

        // Step 2: Create platform roles.

        string[] roles =
        {
            PlatformRoles.SuperAdmin,
            PlatformRoles.User,
            PlatformRoles.ManagedUser,
            PlatformRoles.OrganizationProvisioner
        };

        foreach (string role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var roleResult =
                    await roleManager.CreateAsync(
                        new IdentityRole(role));

                EnsureSuccess(
                    roleResult,
                    $"Creating role {role}");
            }
        }

        // Step 3: Check whether the administrator exists.

        var admin = await userManager.FindByEmailAsync(email);

        if (admin is not null)
        {
            // Never silently elevate an existing ordinary user.

            bool isSuperAdmin = await userManager
                .IsInRoleAsync(
                    admin,
                    PlatformRoles.SuperAdmin);

            if (!isSuperAdmin)
            {
                throw new InvalidOperationException(
                    "The configured administrator email already " +
                    "belongs to a non-SuperAdmin account.");
            }

            if (!admin.IsActive || !admin.EmailConfirmed)
            {
                throw new InvalidOperationException(
                    "The existing administrator is unavailable.");
            }

            return admin.Id;
        }

        // Step 4: Create the administrator account.

        admin = new AppUser
        {
            UserName = email,
            Email = email,
            FirstName = firstName,
            LastName = lastName,
            EmailConfirmed = true,
            IsActive = true,
            JobTitle = "Platform Administrator",
            CreatedAt = DateTimeOffset.UtcNow
        };

        var createResult = await userManager.CreateAsync(
            admin,
            password);

        EnsureSuccess(
            createResult,
            "Creating the administrator");

        // Step 5: Assign the SuperAdmin role.

        var assignResult = await userManager.AddToRoleAsync(
            admin,
            PlatformRoles.SuperAdmin);

        EnsureSuccess(
            assignResult,
            "Assigning the SuperAdmin role");

        return admin.Id;
    }

    private static void EnsureSuccess(
        IdentityResult result,
        string operation)
    {
        if (result.Succeeded)
        {
            return;
        }

        string errors = string.Join(
            "; ",
            result.Errors.Select(error => error.Description));

        throw new InvalidOperationException(
            $"{operation} failed: {errors}");
    }
}