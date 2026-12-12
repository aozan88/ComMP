using ComMP.Application.Common;
using ComMP.Application.IdentityAccess;
using ComMP.Infrastructure.IdentityAccess;
using ComMP.Infrastructure.Persistence;
using ComMP.Infrastructure.Platform;
using ComMP.Infrastructure.Seeding;
using ComMP.Application.Platform;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ComMP.Infrastructure;

public static class DependencyInjection
{
    public const string ReadyTag = "ready";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration, bool isDevelopment)
    {
        services.AddOptions<DatabaseOptions>()
            .Bind(configuration.GetSection(DatabaseOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<AuthOptions>()
            .Bind(configuration.GetSection(AuthOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(o => isDevelopment || !o.SigningKey.StartsWith("dev-", StringComparison.Ordinal),
                "Auth:SigningKey must come from a secret store outside Development.")
            .Validate(o => isDevelopment || !o.HashKey.StartsWith("dev-", StringComparison.Ordinal),
                "Auth:HashKey must come from a secret store outside Development.")
            .ValidateOnStart();

        // Runtime connection: data privileges only. Missing configuration surfaces as "Unreachable" health.
        services.AddDbContext<CommpDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("Default") ?? string.Empty, npgsql =>
                npgsql.MigrationsHistoryTable("__ef_migrations_history", CommpDbContext.Schema)));
        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<CommpDbContext>());

        services.AddScoped<IProductDatabaseProbe, ProductDatabaseProbe>();
        services.AddTransient<DatabaseMigrator>();
        services.AddScoped<DemoSeeder>();

        services.AddSingleton<ISecretHasher, HmacSecretHasher>();
        services.AddSingleton<IAccessTokenIssuer, JwtAccessTokenIssuer>();
        if (isDevelopment)
        {
            // D-06: the development code sink cannot be enabled outside Development.
            services.AddSingleton<DevelopmentOtpSender>();
            services.AddSingleton<IOtpSender>(sp => sp.GetRequiredService<DevelopmentOtpSender>());
        }
        else
        {
            services.AddSingleton<IOtpSender, UnconfiguredOtpSender>();
        }

        services.AddHealthChecks()
            .AddCheck<ProductDatabaseHealthCheck>("database", HealthStatus.Unhealthy, [ReadyTag]);

        return services;
    }
}
