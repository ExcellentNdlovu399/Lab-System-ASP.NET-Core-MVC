using Microsoft.EntityFrameworkCore;
using LabSphere.Infrastructure.Data;
using LabSphere.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace LabSphere.Infrastructure.Seed;

public static class DatabaseInitializer
{
    public static async Task InitializeAsync(
        IServiceProvider serviceProvider,
        IConfiguration configuration)
    {
        // Step 1: Create a dependency injection scope.

        using var scope = serviceProvider.CreateScope();

        var services = scope.ServiceProvider;

        var logger = services
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("DatabaseInitializer");

        logger.LogInformation(
            "Starting LabSphere development initialization.");

        // Step 2: Retrieve Identity services.

        var userManager = services
            .GetRequiredService<UserManager<AppUser>>();

        var roleManager = services
            .GetRequiredService<RoleManager<IdentityRole>>();

        // Step 3: Initialize the Identity database.

        var identityContext = services.GetRequiredService<AppIdentityDbContext>();
        string adminUserId;
        await using (var transaction = await identityContext.Database.BeginTransactionAsync())
        {
            adminUserId = await SeedIdentityData.InitializeAsync(
                userManager, roleManager, configuration);
            await transaction.CommitAsync();
        }

        logger.LogInformation(
            "Identity initialization completed.");

        // Platform administrators must never be members of customer workspaces.
        // Existing demo memberships are retained but cannot be used by SuperAdmin.
        if(configuration.GetValue<bool>("SeedSettings:CreateDemoData"))
            logger.LogWarning("Demo tenant seeding is disabled in Enterprise Access; provision a separate organization administrator.");

        logger.LogInformation(
            "LabSphere initialization completed.");
    }
}