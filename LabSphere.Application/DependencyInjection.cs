using LabSphere.Application.Interfaces;
using LabSphere.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace LabSphere.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(
        this IServiceCollection services)
    {
        services.AddScoped<
            ITenantAccessService,
            TenantAccessService>();

        services.AddScoped<
            IOrganizationService,
            OrganizationService>();

        services.AddScoped<
            ILaboratoryService,
            LaboratoryService>();

        services.AddScoped<WorkspaceService>();

        return services;
    }
}