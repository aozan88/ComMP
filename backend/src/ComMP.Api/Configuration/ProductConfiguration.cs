using ComMP.Application.Platform;

namespace ComMP.Api.Configuration;

/// <summary>
/// Loads the configuration of exactly one product. The product comes from
/// <c>COMMP_PRODUCT</c> (af or budox); its files live in
/// <c>deployments/{product}/appsettings</c>. Nothing is read from the other product.
/// </summary>
internal static class ProductConfiguration
{
    public const string ProductVariable = "COMMP_PRODUCT";
    public const string DeploymentsDirVariable = "COMMP_DEPLOYMENTS_DIR";

    private static readonly string[] KnownKeys = ["af", "budox"];

    /// <summary>Folder of the selected product: deployments/{product}.</summary>
    public static string ProductDirectory(IConfiguration configuration, string contentRoot) =>
        Path.Combine(ResolveDeploymentsDir(configuration[DeploymentsDirVariable], contentRoot), configuration[ProductVariable]!.Trim().ToLowerInvariant());

    public static string AddProductConfiguration(this WebApplicationBuilder builder, string[] args)
    {
        var key = builder.Configuration[ProductVariable]?.Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(key) || !KnownKeys.Contains(key))
        {
            throw new InvalidOperationException(
                $"Set {ProductVariable} to one of: {string.Join(", ", KnownKeys)} (for example with --launch-profile af).");
        }

        var root = ResolveDeploymentsDir(builder.Configuration[DeploymentsDirVariable], builder.Environment.ContentRootPath);
        var dir = Path.Combine(root, key, "appsettings");
        if (!Directory.Exists(dir))
        {
            throw new InvalidOperationException($"Product configuration folder not found: {dir}");
        }

        // Product files sit above appsettings.json; environment variables and
        // command-line arguments still win, so they are added again on top.
        builder.Configuration
            // Relative storage paths in product files are relative to the product folder (deployments/{product}).
            .AddInMemoryCollection([new("Storage:BaseDirectory", Path.Combine(root, key))])
            .AddJsonFile(Path.Combine(dir, "appsettings.json"), optional: false, reloadOnChange: false)
            .AddJsonFile(Path.Combine(dir, $"appsettings.{builder.Environment.EnvironmentName}.json"), optional: true, reloadOnChange: false)
            .AddEnvironmentVariables()
            .AddCommandLine(args);

        var configuredKey = builder.Configuration[$"{ProductOptions.SectionName}:{nameof(ProductOptions.Key)}"];
        if (!string.Equals(configuredKey, key, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"{ProductVariable}={key} but the loaded configuration is for '{configuredKey}'.");
        }

        return key;
    }

    internal static string ResolveDeploymentsDir(string? configured, string contentRoot)
    {
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return Path.GetFullPath(configured);
        }

        for (var dir = new DirectoryInfo(contentRoot); dir is not null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, "deployments");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new InvalidOperationException(
            $"No deployments folder found above {contentRoot}. Set {DeploymentsDirVariable}.");
    }
}
