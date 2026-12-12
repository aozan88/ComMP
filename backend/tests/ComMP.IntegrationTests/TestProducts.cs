using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ComMP.Infrastructure.Persistence;

namespace ComMP.IntegrationTests;

/// <summary>
/// Integration tests use the local PostgreSQL instance of each product (cloud: apt
/// clusters on 5432/5433; CI: service containers; Windows: docker compose), with the
/// connection strings from deployments/{product}/appsettings/appsettings.Development.json.
/// </summary>
internal static class TestProducts
{
    public static readonly string[] Keys = ["af", "budox"];

    public static string RepoRoot { get; } = FindRepoRoot();

    public static IConfiguration DevConfiguration(string product) =>
        new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(RepoRoot, "deployments", product, "appsettings", "appsettings.json"))
            .AddJsonFile(Path.Combine(RepoRoot, "deployments", product, "appsettings", "appsettings.Development.json"))
            .Build();

    public static string Connection(string product, string name) =>
        DevConfiguration(product).GetConnectionString(name)
        ?? throw new InvalidOperationException($"No {name} connection for {product}");

    public static WebApplicationFactory<Program> CreateFactory(string product, IDictionary<string, string?>? overrides = null) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("COMMP_PRODUCT", product);
            if (overrides is not null)
            {
                builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(overrides));
            }
        });

    public static async Task MigrateAsync(WebApplicationFactory<Program> factory)
    {
        using var scope = factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<DatabaseMigrator>().MigrateAsync(TestContext.Current.CancellationToken);
    }

    private static string FindRepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "deployments")) && Directory.Exists(Path.Combine(dir.FullName, "backend")))
            {
                return dir.FullName;
            }
        }

        throw new InvalidOperationException("Repository root not found.");
    }
}
