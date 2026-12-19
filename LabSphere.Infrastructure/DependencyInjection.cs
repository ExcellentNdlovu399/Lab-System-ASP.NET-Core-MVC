using LabSphere.Infrastructure.Data;
using LabSphere.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using LabSphere.Application.Repositories;
using LabSphere.Infrastructure.Repositories;
using LabSphere.Application.Interfaces;
using LabSphere.Infrastructure.Services;

namespace LabSphere.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var defaultConnection =
            configuration.GetConnectionString(
                "DefaultConnection")
            ?? throw new InvalidOperationException(
                "DefaultConnection was not found.");

        var identityConnection =
            configuration.GetConnectionString(
                "IdentityConnection")
            ?? throw new InvalidOperationException(
                "IdentityConnection was not found.");

        services.AddScoped<AuditInterceptor>();
        services.AddDbContext<AppDbContext>((provider, options) =>
        {
            options.UseSqlServer(defaultConnection);
            options.AddInterceptors(provider.GetRequiredService<AuditInterceptor>());
        });

        services.AddDbContext<AppIdentityDbContext>(options =>
        {
            options.UseSqlServer(identityConnection);
        });

        services.AddIdentity<AppUser, IdentityRole>(options =>
        {
            options.Password.RequiredLength = 12;
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = true;

            options.User.RequireUniqueEmail = true;

            options.Lockout.DefaultLockoutTimeSpan =
                TimeSpan.FromMinutes(15);

            options.Lockout.MaxFailedAccessAttempts = 5;

            options.Lockout.AllowedForNewUsers = true;

            options.SignIn.RequireConfirmedEmail = true;
        })
        .AddEntityFrameworkStores<AppIdentityDbContext>()
        .AddDefaultTokenProviders();

        services.ConfigureApplicationCookie(options =>
        {
            options.LoginPath = "/Account/Login";

            options.AccessDeniedPath =
                "/Account/AccessDenied";

            options.Cookie.HttpOnly = true;

            options.Cookie.SecurePolicy =
                Microsoft.AspNetCore.Http
                    .CookieSecurePolicy.Always;

            options.ExpireTimeSpan =
                TimeSpan.FromHours(8);

            options.SlidingExpiration = true;
        });

        // Register laboratory repositories

        services.AddScoped<
            IOrganizationRepository,
            OrganizationRepository>();

        services.AddScoped<
            IDepartmentRepository,
            DepartmentRepository>();

        services.AddScoped<
            ILaboratoryRepository,
            LaboratoryRepository>();

        services.AddScoped<
            IOrganizationMemberRepository,
            OrganizationMemberRepository>();

        // Register RepositoryWrapper

        services.AddScoped<
            IRepositoryWrapper,
            RepositoryWrapper>();
        // Register access to the current HTTP request.

        services.AddHttpContextAccessor();

        // Register the current user service.

        services.AddScoped<
            ICurrentUserService,
            CurrentUserService>();


        services.AddScoped<IWorkspaceReadStore, WorkspaceReadStore>();
        services.AddScoped<IAccountDirectory, AccountDirectory>();
        services.AddScoped<LabSphere.Application.Operations.IOperations, OperationsService>();
        services.AddHttpClient("LabSphereAI", c => c.Timeout = TimeSpan.FromMinutes(5))
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false });
        services.AddHttpClient("LabSpherePubChem", c => c.Timeout = TimeSpan.FromSeconds(20))
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
        services.AddDataProtection();
        services.AddSingleton<LabSphere.Infrastructure.AI.AiWorkGate>();
        services.AddScoped<LabSphere.Infrastructure.AI.LocalOcr>();
        services.AddScoped<LabSphere.Infrastructure.AI.EvidenceExtractor>();
        services.AddScoped<LabSphere.Infrastructure.AI.EvidenceAnalysis>();
        services.AddScoped<LabSphere.Application.AI.IAiProvider, LabSphere.Infrastructure.AI.AiProvider>();
        services.AddScoped<LabSphere.Application.AI.IAiAssistant, LabSphere.Infrastructure.AI.AiAssistant>();
        return services;
    }
}