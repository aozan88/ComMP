using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using ComMP.Application.Common;
using ComMP.Application.IdentityAccess;
using ComMP.Application.Finance;
using ComMP.Infrastructure.IdentityAccess;
using ComMP.Application.Content;
using ComMP.Infrastructure.Media;
using ComMP.Infrastructure.Payments;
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

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration, bool isDevelopment, bool isProduction = false, bool isDemo = false)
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
        else if (isDemo)
        {
            // D-36: hosted demo only; the inbox is read with a shared key from the server's env file.
            services.AddOptions<DemoInboxOptions>()
                .Bind(configuration.GetSection(DemoInboxOptions.SectionName))
                .Validate(o => o.Key is { Length: >= 32 }, "DemoInbox:Key must be at least 32 characters.")
                .Validate(o => o.Key?.StartsWith("dev-", StringComparison.Ordinal) != true, "DemoInbox:Key must come from the server's env file.")
                .ValidateOnStart();
            services.AddSingleton<DemoInboxOtpSender>();
            services.AddSingleton<IOtpSender>(sp => sp.GetRequiredService<DemoInboxOtpSender>());
        }
        else
        {
            services.AddSingleton<IOtpSender, UnconfiguredOtpSender>();
        }

        // Payments (D-09): Demo-1 ships only the simulator, which can never run in Production.
        services.AddOptions<PaymentOptions>()
            .Bind(configuration.GetSection(PaymentOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(o => o.Provider == SimulatorDriver.ProviderName, "Payments:Provider: only 'simulated' exists in Demo-1.")
            .Validate(o => !isProduction || o.Provider != SimulatorDriver.ProviderName,
                "The DEMO ONLY payment simulator cannot be enabled in Production.")
            .Validate(o => o.SimulatorWebhookSecret.Length >= 32, "Payments:SimulatorWebhookSecret must be at least 32 characters.")
            .Validate(o => isDevelopment || !o.SimulatorWebhookSecret.StartsWith("dev-", StringComparison.Ordinal),
                "Payments:SimulatorWebhookSecret must come from a secret store outside Development.")
            .ValidateOnStart();
        services.AddSingleton<SimulatedPaymentProvider>();
        services.AddSingleton<IPaymentProvider>(sp => sp.GetRequiredService<SimulatedPaymentProvider>());
        services.AddSingleton<ISimulatorSigner>(sp => sp.GetRequiredService<SimulatedPaymentProvider>());

        // Media (D-11): local disk until the S3-compatible adapter exists; one folder per product.
        services.AddOptions<StorageOptions>()
            .Bind(configuration.GetSection(StorageOptions.SectionName))
            .Validate(o => o.Provider == "local", "Storage:Provider: only 'local' exists in Demo-1.")
            .Validate(o => !string.IsNullOrWhiteSpace(o.LocalRoot), "Storage:LocalRoot is required.")
            .ValidateOnStart();
        services.AddSingleton<IObjectStorage>(sp => new LocalObjectStorage(sp.GetRequiredService<IOptions<StorageOptions>>(),
            sp.GetService<IHostEnvironment>()?.ContentRootPath ?? Directory.GetCurrentDirectory()));
        services.AddSingleton<IImageProcessor, SkiaImageProcessor>();

        services.AddHealthChecks()
            .AddCheck<ProductDatabaseHealthCheck>("database", HealthStatus.Unhealthy, [ReadyTag]);

        return services;
    }
}
