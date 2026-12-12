using ComMP.Application.Audit;
using ComMP.Application.IdentityAccess;
using ComMP.Application.Organization;

namespace ComMP.Api.Endpoints;

public sealed record SwitchBranchRequest(Guid BranchId);

internal static class AccessEndpoints
{
    public static IEndpointRouteBuilder MapAccessEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/organization", async (OrganizationQueries q, CancellationToken ct) =>
                TypedResults.Ok(await q.StructureAsync(ct).ConfigureAwait(false)))
            .WithTags("Organization").WithName("GetOrganization")
            .WithSummary("Public: the organization, its branches and sub-organizations.");

        var me = app.MapGroup("/api/me").WithTags("Me").RequireAuthorization();
        me.MapGet("/", async (MeService s, CancellationToken ct) => TypedResults.Ok(await s.GetAsync(ct).ConfigureAwait(false)))
            .WithName("GetMe")
            .WithSummary("The signed-in person: relationships, role assignments, authorized branches, active branch and its permissions.");
        me.MapPut("/context", async (SwitchBranchRequest body, MeService s, CancellationToken ct) =>
                TypedResults.Ok(await s.SwitchBranchAsync(body.BranchId, ct).ConfigureAwait(false)))
            .WithName("SwitchBranch")
            .WithSummary("Switch the active branch to an authorized branch. Does not change any default branch. Audited.")
            .ProducesProblem(StatusCodes.Status403Forbidden);

        var admin = app.MapGroup("/api/admin").WithTags("Access administration").RequireAuthorization();
        admin.MapGet("/people", async (string? search, PeopleDirectory d, CancellationToken ct) =>
                TypedResults.Ok(await d.ListAsync(search, ct).ConfigureAwait(false)))
            .WithName("ListPeopleForAccess").ProducesProblem(StatusCodes.Status403Forbidden);
        admin.MapGet("/people/{personId:guid}/access", async (Guid personId, AccessAdministration a, CancellationToken ct) =>
                TypedResults.Ok(await a.GetAsync(personId, ct).ConfigureAwait(false)))
            .WithName("GetPersonAccess").ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status404NotFound);
        admin.MapPost("/role-assignments", async (GrantRoleRequest body, AccessAdministration a, CancellationToken ct) =>
                TypedResults.Ok(await a.GrantAsync(body, ct).ConfigureAwait(false)))
            .WithName("GrantRole").WithSummary("Grant a permission role at a scope. Audited.")
            .ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status409Conflict);
        admin.MapDelete("/role-assignments/{assignmentId:guid}", async (Guid assignmentId, AccessAdministration a, CancellationToken ct) =>
            {
                await a.RevokeAsync(assignmentId, ct).ConfigureAwait(false);
                return TypedResults.NoContent();
            })
            .WithName("RevokeRole").WithSummary("Revoke a role assignment. Audited.").ProducesProblem(StatusCodes.Status403Forbidden);
        admin.MapPost("/branch-access", async (GrantBranchAccessRequest body, AccessAdministration a, CancellationToken ct) =>
            {
                await a.GrantBranchAccessAsync(body, ct).ConfigureAwait(false);
                return TypedResults.NoContent();
            })
            .WithName("GrantBranchAccess").ProducesProblem(StatusCodes.Status403Forbidden);
        admin.MapGet("/audit", async (int? take, AuditQueries q, CancellationToken ct) =>
                TypedResults.Ok(await q.RecentAsync(take, ct).ConfigureAwait(false)))
            .WithName("ListAuditEvents").ProducesProblem(StatusCodes.Status403Forbidden);

        return app;
    }
}
