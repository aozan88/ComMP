using ComMP.Application.Common;
using ComMP.Application.IdentityAccess;
using ComMP.Application.Organization;
using ComMP.Domain.IdentityAccess;
using Microsoft.EntityFrameworkCore;

namespace ComMP.Application.Audit;

public sealed record AuditEventDto(
    Guid Id,
    DateTimeOffset OccurredAtUtc,
    Guid? ActorPersonId,
    string? ActorName,
    string Action,
    string EntityType,
    Guid? EntityId,
    Guid? ActiveBranchId,
    string? Summary);

public sealed class AuditQueries(IAppDbContext db, AccessService access, OrganizationContext org)
{
    /// <summary>Organization-wide Audit.Read sees everything; branch-scoped sees events made while acting in its branches.</summary>
    public async Task<IReadOnlyList<AuditEventDto>> RecentAsync(int? take, CancellationToken ct)
    {
        var organizationId = await org.OrganizationIdAsync(ct).ConfigureAwait(false);
        var branches = await access.BranchesWithAsync(Permissions.AuditRead, organizationId, ct).ConfigureAwait(false);
        if (branches is { Count: 0 })
        {
            throw new ForbiddenException(Permissions.AuditRead);
        }

        var query = db.AuditEvents.AsNoTracking();
        if (branches is not null)
        {
            query = query.Where(e => e.ActiveBranchId != null && branches.Contains(e.ActiveBranchId.Value));
        }

        return await query
            .OrderByDescending(e => e.OccurredAtUtc)
            .Take(Paging.Clamp(take, 100, 500))
            .Select(e => new AuditEventDto(
                e.Id, e.OccurredAtUtc, e.ActorPersonId,
                db.People.Where(p => p.Id == e.ActorPersonId).Select(p => p.GivenName + " " + p.FamilyName).FirstOrDefault(),
                e.Action, e.EntityType, e.EntityId, e.ActiveBranchId, e.Summary))
            .ToListAsync(ct).ConfigureAwait(false);
    }
}
