using ComMP.Application.Audit;
using ComMP.Application.IdentityAccess;
using ComMP.Application.Organization;
using ComMP.Application.Platform;
using Microsoft.Extensions.DependencyInjection;

namespace ComMP.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<GetSystemStatus>();

        services.AddScoped<OrganizationContext>();
        services.AddScoped<OrganizationQueries>();
        services.AddScoped<ScopeNames>();
        services.AddScoped<AccessService>();
        services.AddScoped<AuditLog>();
        services.AddScoped<AuditQueries>();
        services.AddScoped<AuthService>();
        services.AddScoped<MeService>();
        services.AddScoped<AccessAdministration>();
        services.AddScoped<PeopleDirectory>();

        return services;
    }
}
