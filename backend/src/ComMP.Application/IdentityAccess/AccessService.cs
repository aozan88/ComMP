using ComMP.Application.Common;
using ComMP.Domain.IdentityAccess;
using Microsoft.EntityFrameworkCore;

namespace ComMP.Application.IdentityAccess;

/// <summary>
/// Loads the caller's role assignments once per request and answers permission checks
/// at a scope (D-13). Relationships are not consulted (O-2).
/// </summary>
public sealed class AccessService(IAppDbContext db, ICurrentUser user, TimeProvider clock)
{
    private AccessProfile? _profile;

    public DateTimeOffset Now => clock.GetUtcNow();

    public async Task<AccessProfile> ProfileAsync(CancellationToken ct)
    {
        if (_profile is not null)
        {
            return _profile;
        }

        var personId = user.RequirePersonId();
        var assignments = await db.RoleAssignments.AsNoTracking()
            .Where(a => a.PersonId == personId && a.RevokedAtUtc == null)
            .ToListAsync(ct).ConfigureAwait(false);
        _profile = new AccessProfile(personId, assignments);
        return _profile;
    }

    public async Task<bool> HasAsync(string permission, AccessScope scope, CancellationToken ct) =>
        (await ProfileAsync(ct).ConfigureAwait(false)).Has(permission, scope, Now);

    public async Task RequireAsync(string permission, AccessScope scope, CancellationToken ct)
    {
        if (!await HasAsync(permission, scope, ct).ConfigureAwait(false))
        {
            throw new ForbiddenException(permission);
        }
    }

    public async Task RequireAnywhereAsync(string permission, CancellationToken ct)
    {
        if (!(await ProfileAsync(ct).ConfigureAwait(false)).HasAnywhere(permission, Now))
        {
            throw new ForbiddenException(permission);
        }
    }

    /// <summary>
    /// Branches where <paramref name="permission"/> holds: every branch for an organization-wide grant,
    /// otherwise the branches named by branch-scoped grants. Null means "all branches".
    /// </summary>
    public async Task<IReadOnlySet<Guid>?> BranchesWithAsync(string permission, Guid organizationId, CancellationToken ct)
    {
        var profile = await ProfileAsync(ct).ConfigureAwait(false);
        var grants = profile.ValidAssignments(Now)
            .Where(a => a.OrganizationId == organizationId && RoleCatalog.PermissionsOf(a.Role).Contains(permission))
            .ToList();
        if (grants.Any(a => a.ScopeKind == ScopeKind.Organization))
        {
            return null;
        }

        return grants.Where(a => a.ScopeKind == ScopeKind.Branch).Select(a => a.ScopeId).ToHashSet();
    }
}
