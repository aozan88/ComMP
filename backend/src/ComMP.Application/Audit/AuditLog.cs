using ComMP.Application.Common;
using ComMP.Domain.Audit;
using Microsoft.EntityFrameworkCore;

namespace ComMP.Application.Audit;

/// <summary>Adds audit events to the current unit of work; they are saved with the change they describe.</summary>
public sealed class AuditLog(IAppDbContext db, ICurrentUser user, TimeProvider clock)
{
    public async Task RecordAsync(string action, string entityType, Guid? entityId, string? summary, CancellationToken ct, Guid? actorPersonId = null)
    {
        Guid? activeBranch = null;
        if (user.UserAccountId is { } accountId)
        {
            activeBranch = await db.UserAccounts.Where(a => a.Id == accountId)
                .Select(a => a.ActiveBranchId).FirstOrDefaultAsync(ct).ConfigureAwait(false);
        }

        db.AuditEvents.Add(new AuditEvent(
            clock.GetUtcNow(), actorPersonId ?? user.PersonId, action, entityType, entityId, activeBranch, summary, user.CorrelationId));
    }
}
