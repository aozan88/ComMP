using ComMP.Application.Platform;
using ComMP.Infrastructure.Persistence;
using ComMP.Infrastructure.Platform;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ComMP.Infrastructure;

public static class DependencyInjection
{
    public const string ReadyTag = "ready";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<DatabaseOptions>()
            .Bind(configuration.GetSection(DatabaseOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // Runtime connection: data privileges only. Missing configuration surfaces as "Unreachable" health.
        services.AddDbContext<CommpDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("Default") ?? string.Empty, npgsql =>
                npgsql.MigrationsHistoryTable("__ef_migrations_history", CommpDbContext.Schema)));

        services.AddScoped<IProductDatabaseProbe, ProductDatabaseProbe>();
        services.AddTransient<DatabaseMigrator>();

        services.AddHealthChecks()
            .AddCheck<ProductDatabaseHealthCheck>("database", HealthStatus.Unhealthy, [ReadyTag]);

        return services;
    }
}
