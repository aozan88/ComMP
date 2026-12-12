using ComMP.Application.Platform;

namespace ComMP.Api.Endpoints;

internal static class SystemEndpoints
{
    public static IEndpointRouteBuilder MapSystemEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/system").WithTags("System");

        group.MapGet("/status", async (GetSystemStatus handler, CancellationToken cancellationToken) =>
                TypedResults.Ok(await handler.HandleAsync(cancellationToken).ConfigureAwait(false)))
            .WithName("GetSystemStatus")
            .WithSummary("Product identity and health of this API")
            .WithDescription("Public. Used by the web and mobile shells to show the product name and theme.")
            .Produces<SystemStatus>();

        return app;
    }
}
