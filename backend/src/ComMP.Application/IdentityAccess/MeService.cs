using ComMP.Application.Audit;
using ComMP.Application.Common;
using ComMP.Application.Organization;
using ComMP.Domain.IdentityAccess;
using Microsoft.EntityFrameworkCore;

namespace ComMP.Application.IdentityAccess;

public sealed record RelationshipDto(
    Guid Id,
    string Type,
    string State,
    Guid OrganizationId,
    Guid? SubOrganizationId,
    string UnitName,
    Guid? DefaultBranchId,
    string? DefaultBranchName);

public sealed record RoleAssignmentDto(
    Guid Id,
    string Role,
    string ScopeKind,
    Guid ScopeId,
    string ScopeName,
    DateTimeOffset ValidFromUtc,
    DateTimeOffset? ValidToUtc,
    bool IsActive);

public sealed record AuthorizedBranchDto(Guid Id, string Name, bool IsDefault);

public sealed record MeDto(
    Guid PersonId,
    Guid UserAccountId,
    string GivenName,
    string FamilyName,
    string DisplayName,
    string PreferredLanguage,
    string LoginContact,
    IReadOnlyList<RelationshipDto> Relationships,
    IReadOnlyList<RoleAssignmentDto> Roles,
    IReadOnlyList<AuthorizedBranchDto> AuthorizedBranches,
    Guid? ActiveBranchId,
    IReadOnlyList<string> PermissionsInActiveBranch);

public sealed class MeService(IAppDbContext db, ICurrentUser user, AccessService access, OrganizationContext org, AuditLog audit, ScopeNames names)
{
    public async Task<MeDto> GetAsync(CancellationToken ct)
    {
        var accountId = user.RequireUserAccountId();
        var account = await db.UserAccounts.AsNoTracking().SingleOrDefaultAsync(a => a.Id == accountId, ct).ConfigureAwait(false)
            ?? throw new AuthenticationFailedException();
        var person = await db.People.AsNoTracking().SingleAsync(p => p.Id == account.PersonId, ct).ConfigureAwait(false);
        var organizationId = await org.OrganizationIdAsync(ct).ConfigureAwait(false);

        var relationships = await RelationshipsOfAsync(person.Id, ct).ConfigureAwait(false);
        var roles = await RolesOfAsync(person.Id, ct).ConfigureAwait(false);
        var branches = await AuthorizedBranchesAsync(person.Id, organizationId, ct).ConfigureAwait(false);

        var permissions = new List<string>();
        if (account.ActiveBranchId is { } active)
        {
            var profile = await access.ProfileAsync(ct).ConfigureAwait(false);
            var scope = AccessScope.Branch(organizationId, active);
            permissions.AddRange(Permissions.All.Where(p => profile.Has(p, scope, access.Now)));
        }

        return new MeDto(person.Id, account.Id, person.GivenName, person.FamilyName, person.DisplayName, person.PreferredLanguage,
            account.LoginContact, relationships, roles, branches, account.ActiveBranchId, permissions);
    }

    /// <summary>Changes the active branch (UI context). Does not change any default branch. Audited.</summary>
    public async Task<MeDto> SwitchBranchAsync(Guid branchId, CancellationToken ct)
    {
        var accountId = user.RequireUserAccountId();
        var account = await db.UserAccounts.SingleAsync(a => a.Id == accountId, ct).ConfigureAwait(false);
        var organizationId = await org.OrganizationIdAsync(ct).ConfigureAwait(false);
        var allowed = await AuthorizedBranchesAsync(account.PersonId, organizationId, ct).ConfigureAwait(false);
        if (allowed.All(b => b.Id != branchId))
        {
            throw new ForbiddenException(Permissions.BranchSwitch);
        }

        var previous = account.ActiveBranchId;
        account.SwitchBranch(branchId);
        await audit.RecordAsync("context.switched", "Branch", branchId, previous is null ? null : $"from={previous}", ct).ConfigureAwait(false);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return await GetAsync(ct).ConfigureAwait(false);
    }

    internal async Task<IReadOnlyList<RelationshipDto>> RelationshipsOfAsync(Guid personId, CancellationToken ct)
    {
        var rows = await db.Memberships.AsNoTracking().Where(m => m.PersonId == personId)
            .OrderBy(m => m.SubOrganizationId != null).ThenBy(m => m.StartedAtUtc).ToListAsync(ct).ConfigureAwait(false);
        var result = new List<RelationshipDto>(rows.Count);
        foreach (var m in rows)
        {
            var unit = m.SubOrganizationId is { } s
                ? await names.NameAsync(ScopeKind.SubOrganization, s, ct).ConfigureAwait(false)
                : await names.NameAsync(ScopeKind.Organization, m.OrganizationId, ct).ConfigureAwait(false);
            var branch = m.DefaultBranchId is { } b ? await names.NameAsync(ScopeKind.Branch, b, ct).ConfigureAwait(false) : null;
            result.Add(new RelationshipDto(m.Id, m.Type.ToString(), m.State.ToString(), m.OrganizationId, m.SubOrganizationId, unit, m.DefaultBranchId, branch));
        }

        return result;
    }

    internal async Task<IReadOnlyList<RoleAssignmentDto>> RolesOfAsync(Guid personId, CancellationToken ct)
    {
        var now = access.Now;
        var rows = await db.RoleAssignments.AsNoTracking().Where(a => a.PersonId == personId && a.RevokedAtUtc == null)
            .OrderBy(a => a.Role).ToListAsync(ct).ConfigureAwait(false);
        var result = new List<RoleAssignmentDto>(rows.Count);
        foreach (var a in rows)
        {
            result.Add(new RoleAssignmentDto(a.Id, a.Role.ToString(), a.ScopeKind.ToString(), a.ScopeId,
                await names.NameAsync(a.ScopeKind, a.ScopeId, ct).ConfigureAwait(false), a.ValidFromUtc, a.ValidToUtc, a.IsValidAt(now)));
        }

        return result;
    }

    /// <summary>
    /// Default branches of active memberships, granted branch access, and branches covered by valid
    /// role assignments (every branch for an organization-wide role).
    /// </summary>
    internal async Task<IReadOnlyList<AuthorizedBranchDto>> AuthorizedBranchesAsync(Guid personId, Guid organizationId, CancellationToken ct)
    {
        var now = access.Now;
        var defaults = await db.Memberships.AsNoTracking()
            .Where(m => m.PersonId == personId && m.State == RelationshipState.Active && m.DefaultBranchId != null)
            .Select(m => m.DefaultBranchId!.Value).ToListAsync(ct).ConfigureAwait(false);
        var granted = await db.BranchAccesses.AsNoTracking().Where(b => b.PersonId == personId && b.RevokedAtUtc == null)
            .Select(b => b.BranchId).ToListAsync(ct).ConfigureAwait(false);
        var assignments = (await db.RoleAssignments.AsNoTracking().Where(a => a.PersonId == personId && a.RevokedAtUtc == null)
            .ToListAsync(ct).ConfigureAwait(false)).Where(a => a.IsValidAt(now)).ToList();

        var branches = await db.Branches.AsNoTracking().Where(b => b.OrganizationId == organizationId).OrderBy(b => b.Name)
            .Select(b => new { b.Id, b.Name }).ToListAsync(ct).ConfigureAwait(false);
        var orgWide = assignments.Any(a => a.ScopeKind == ScopeKind.Organization);
        var byRole = assignments.Where(a => a.ScopeKind == ScopeKind.Branch).Select(a => a.ScopeId).ToHashSet();

        return branches
            .Where(b => orgWide || defaults.Contains(b.Id) || granted.Contains(b.Id) || byRole.Contains(b.Id))
            .Select(b => new AuthorizedBranchDto(b.Id, b.Name, defaults.Contains(b.Id)))
            .ToList();
    }
}
