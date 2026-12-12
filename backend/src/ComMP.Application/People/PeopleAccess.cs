using ComMP.Application.Common;
using ComMP.Application.IdentityAccess;
using ComMP.Application.Organization;
using ComMP.Domain.IdentityAccess;
using Microsoft.EntityFrameworkCore;

namespace ComMP.Application.People;

/// <summary>Where a permission holds: everywhere, or in some branches and sub-organizations.</summary>
public sealed record ScopeGrant(bool OrganizationWide, IReadOnlySet<Guid> Branches, IReadOnlySet<Guid> SubOrganizations)
{
    public bool IsEmpty => !OrganizationWide && Branches.Count == 0 && SubOrganizations.Count == 0;
}

/// <summary>
/// Scope-aware access to person records (D-13). A person belongs to the branches of their
/// relationships (default branch) and registration, and to the sub-organizations they relate to.
/// </summary>
public sealed class PeopleAccess(IAppDbContext db, AccessService access, OrganizationContext org)
{
    public async Task<ScopeGrant> GrantAsync(string permission, CancellationToken ct)
    {
        var organizationId = await org.OrganizationIdAsync(ct).ConfigureAwait(false);
        var profile = await access.ProfileAsync(ct).ConfigureAwait(false);
        var grants = profile.ValidAssignments(access.Now)
            .Where(a => a.OrganizationId == organizationId && RoleCatalog.PermissionsOf(a.Role).Contains(permission))
            .ToList();
        return new ScopeGrant(
            grants.Any(a => a.ScopeKind == ScopeKind.Organization),
            grants.Where(a => a.ScopeKind == ScopeKind.Branch).Select(a => a.ScopeId).ToHashSet(),
            grants.Where(a => a.ScopeKind == ScopeKind.SubOrganization).Select(a => a.ScopeId).ToHashSet());
    }

    /// <summary>People visible under <paramref name="grant"/>.</summary>
    public IQueryable<Domain.People.Person> Visible(ScopeGrant grant)
    {
        if (grant.OrganizationWide)
        {
            return db.People;
        }

        var branches = grant.Branches;
        var subs = grant.SubOrganizations;
        return db.People.Where(p =>
            (p.RegisteredBranchId != null && branches.Contains(p.RegisteredBranchId.Value))
            || db.Memberships.Any(m => m.PersonId == p.Id && m.State != RelationshipState.Ended
                && ((m.DefaultBranchId != null && branches.Contains(m.DefaultBranchId.Value))
                    || (m.SubOrganizationId != null && subs.Contains(m.SubOrganizationId.Value)))));
    }

    public async Task<bool> CanAsync(string permission, Guid personId, CancellationToken ct)
    {
        var grant = await GrantAsync(permission, ct).ConfigureAwait(false);
        return !grant.IsEmpty && await Visible(grant).AnyAsync(p => p.Id == personId, ct).ConfigureAwait(false);
    }

    /// <summary>Throws 404 when the person is outside every scope where the caller holds the permission.</summary>
    public async Task RequireAsync(string permission, Guid personId, CancellationToken ct)
    {
        var grant = await GrantAsync(permission, ct).ConfigureAwait(false);
        if (grant.IsEmpty)
        {
            throw new ForbiddenException(permission);
        }

        if (!await Visible(grant).AnyAsync(p => p.Id == personId, ct).ConfigureAwait(false))
        {
            throw new NotFoundException("Person");
        }
    }
}
