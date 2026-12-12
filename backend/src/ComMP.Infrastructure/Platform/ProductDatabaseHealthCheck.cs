using ComMP.Application.Platform;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ComMP.Infrastructure.Platform;

internal sealed class ProductDatabaseHealthCheck(IProductDatabaseProbe probe) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var state = await probe.CheckAsync(cancellationToken).ConfigureAwait(false);
        return state == ProductDatabaseState.Healthy
            ? HealthCheckResult.Healthy()
            : new HealthCheckResult(context.Registration.FailureStatus, state.ToString());
    }
}
