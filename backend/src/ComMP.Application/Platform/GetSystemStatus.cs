using System.Reflection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace ComMP.Application.Platform;

public sealed class GetSystemStatus(
    IOptions<ProductOptions> product,
    IProductDatabaseProbe probe,
    IHostEnvironment environment,
    TimeProvider clock)
{
    private static readonly string Version =
        typeof(GetSystemStatus).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
        ?? "0.0.0";

    public async Task<SystemStatus> HandleAsync(CancellationToken cancellationToken)
    {
        var options = product.Value;
        var database = await probe.CheckAsync(cancellationToken).ConfigureAwait(false);

        return new SystemStatus(
            options.ProductId,
            options.Key,
            options.DisplayName,
            options.Theme,
            database == ProductDatabaseState.Healthy ? "Healthy" : "Unhealthy",
            database.ToString(),
            environment.EnvironmentName,
            Version,
            clock.GetUtcNow());
    }
}
