using ComMP.Api.Auth;
using ComMP.Api.Configuration;
using ComMP.Api.Endpoints;
using ComMP.Api.Errors;
using ComMP.Api.Logging;
using ComMP.Application;
using ComMP.Application.Platform;
using ComMP.Infrastructure;
using ComMP.Infrastructure.Persistence;
using ComMP.Infrastructure.Seeding;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using System.Globalization;
using Serilog;
using Serilog.Formatting.Compact;

Log.Logger = new LoggerConfiguration().WriteTo.Console(formatProvider: CultureInfo.InvariantCulture).CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);
    var productKey = builder.AddProductConfiguration(args);
    // Hosted demo (D-35/D-36): synthetic data on a server; neither Development nor Production.
    var isDemo = builder.Environment.IsEnvironment(DemoEnvironment.Name);

    builder.Services.AddSerilog((services, logger) =>
    {
        logger.ReadFrom.Configuration(builder.Configuration)
            .ReadFrom.Services(services)
            .Enrich.FromLogContext()
            .Enrich.WithProperty("Product", productKey);
        if (builder.Environment.IsDevelopment())
        {
            logger.WriteTo.Console(
                outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] [{Product}] {Message:lj} {CorrelationId}{NewLine}{Exception}",
                formatProvider: CultureInfo.InvariantCulture);
        }
        else
        {
            logger.WriteTo.Console(new RenderedCompactJsonFormatter());
        }
    });

    builder.Services.AddOptions<ProductOptions>()
        .Bind(builder.Configuration.GetSection(ProductOptions.SectionName))
        .ValidateDataAnnotations()
        .ValidateOnStart();
    builder.Services.AddSingleton(TimeProvider.System);
    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration, builder.Environment.IsDevelopment(), builder.Environment.IsProduction(), isDemo);
    builder.Services.AddCommpAuthentication(builder.Configuration);
    builder.Services.AddProblemDetails();
    builder.Services.AddExceptionHandler<ProblemExceptionHandler>();
    builder.Services.AddOpenApi(options => options.AddDocumentTransformer<BearerSecurityTransformer>());

    var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
    builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
        policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod().AllowCredentials().WithExposedHeaders("Content-Disposition")
            .WithExposedHeaders(CorrelationIdMiddleware.HeaderName)));

    var app = builder.Build();

    if (args.Contains("migrate", StringComparer.OrdinalIgnoreCase))
    {
        using var scope = app.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<DatabaseMigrator>()
            .MigrateAsync(app.Lifetime.ApplicationStopping).ConfigureAwait(false);
        return 0;
    }

    if (args.Contains("seed", StringComparer.OrdinalIgnoreCase))
    {
        if (app.Environment.IsProduction())
        {
            throw new InvalidOperationException("Demo seed data is never loaded in Production.");
        }

        var seedFile = Path.Combine(ProductConfiguration.ProductDirectory(app.Configuration, app.Environment.ContentRootPath), "seed", "seed.json");
        using var scope = app.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<DemoSeeder>().SeedAsync(seedFile, app.Lifetime.ApplicationStopping).ConfigureAwait(false);
        return 0;
    }

    app.UseMiddleware<CorrelationIdMiddleware>();
    app.UseSerilogRequestLogging();
    app.UseExceptionHandler(new ExceptionHandlerOptions
    {
        // Expected outcomes (401/403/404/400) are not errors; keep them out of the error log.
        SuppressDiagnosticsCallback = c => ProblemExceptionHandler.IsExpected(c.Exception),
    });
    app.UseCors();
    app.UseAuthentication();
    app.UseAuthorization();
    app.UseRateLimiter();

    app.MapOpenApi();
    app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
    app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = c => c.Tags.Contains(ComMP.Infrastructure.DependencyInjection.ReadyTag) });
    app.MapSystemEndpoints();
    app.MapAuthEndpoints(app.Environment.IsDevelopment(), isDemo);
    app.MapAccessEndpoints();
    app.MapPeopleEndpoints();
    app.MapEventsEndpoints();
    app.MapFinanceEndpoints();
    app.MapContentEndpoints();

    await app.RunAsync().ConfigureAwait(false);
    return 0;
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "ComMP API terminated unexpectedly");
    return 1;
}
finally
{
    await Log.CloseAndFlushAsync().ConfigureAwait(false);
}

/// <summary>Entry point; public for WebApplicationFactory in integration tests.</summary>
public partial class Program;
