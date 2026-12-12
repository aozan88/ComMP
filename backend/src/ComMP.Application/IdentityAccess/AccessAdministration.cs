using ComMP.Application.Audit;
using ComMP.Application.Common;
using ComMP.Application.Organization;
using ComMP.Domain.Common;
using ComMP.Domain.IdentityAccess;
using Microsoft.EntityFrameworkCore;

namespace ComMP.Application.IdentityAccess;

public sealed record PersonAccessDto(
    Guid PersonId,
    string DisplayName,
    bool HasAccount,
    IReadOnlyList<RelationshipDto> Relationships,
    IReadOnlyList<RoleAssignmentDto> Roles,
    IReadOnlyList<AuthorizedBranchDto> AuthorizedBranches);

public sealed record GrantRoleRequest(Guid PersonId, string Role, string ScopeKind, Guid ScopeId, DateTimeOffset? ValidToUtc);

public sealed record GrantBranchAccessRequest(Guid PersonId, Guid BranchId);

/// <summary>Grants and revokes permission roles and branch access. Every change is audited.</summary>
public sealed class AccessAdministration(
    IAppDbContext db,
    ICurrentUser user,
    AccessService access,
    OrganizationContext org,
    MeService me,
    ScopeNames names,
    AuditLog audit)
{
    public async Task<PersonAccessDto> GetAsync(Guid personId, CancellationToken ct)
    {
        await access.RequireAnywhereAsync(Permissions.RolesManage, ct).ConfigureAwait(false);
        var person = await db.People.AsNoTracking().SingleOrDefaultAsync(p => p.Id == personId, ct).ConfigureAwait(false)
            ?? throw new NotFoundException("Person");
        var organizationId = await org.OrganizationIdAsync(ct).ConfigureAwait(false);
        var hasAccount = await db.UserAccounts.AnyAsync(a => a.PersonId == personId, ct).ConfigureAwait(false);
        return new PersonAccessDto(person.Id, person.DisplayName, hasAccount,
            await me.RelationshipsOfAsync(personId, ct).ConfigureAwait(false),
            await me.RolesOfAsync(personId, ct).ConfigureAwait(false),
            await me.AuthorizedBranchesAsync(personId, organizationId, ct).ConfigureAwait(false));
    }

    public async Task<RoleAssignmentDto> GrantAsync(GrantRoleRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var actor = user.RequirePersonId();
        if (!Enum.TryParse<PermissionRole>(request.Role, ignoreCase: false, out var role) || !Enum.IsDefined(role))
        {
            throw new DomainException("validation", $"Unknown role '{request.Role}'.");
        }

        if (!Enum.TryParse<ScopeKind>(request.ScopeKind, ignoreCase: false, out var kind) || !Enum.IsDefined(kind))
        {
            throw new DomainException("validation", $"Unknown scope kind '{request.ScopeKind}'.");
        }

        if (request.PersonId == actor)
        {
            throw new ForbiddenException(Permissions.RolesManage);
        }

        var organizationId = await org.OrganizationIdAsync(ct).ConfigureAwait(false);
        var scope = await names.ResolveAsync(organizationId, kind, request.ScopeId, ct).ConfigureAwait(false);
        await RequireCanManageAsync(role, scope, ct).ConfigureAwait(false);

        if (!await db.People.AnyAsync(p => p.Id == request.PersonId, ct).ConfigureAwait(false))
        {
            throw new NotFoundException("Person");
        }

        var now = access.Now;
        var duplicate = (await db.RoleAssignments.Where(a => a.PersonId == request.PersonId && a.Role == role && a.ScopeKind == kind && a.ScopeId == request.ScopeId && a.RevokedAtUtc == null)
            .ToListAsync(ct).ConfigureAwait(false)).Any(a => a.IsValidAt(now));
        if (duplicate)
        {
            throw new DomainException("conflict", "The person already holds this role at this scope.");
        }

        var assignment = new ScopedRoleAssignment(Guid.CreateVersion7(), request.PersonId, role, organizationId, kind, request.ScopeId, now, request.ValidToUtc, actor);
        db.RoleAssignments.Add(assignment);
        await audit.RecordAsync("role.granted", nameof(ScopedRoleAssignment), assignment.Id,
            $"person={request.PersonId} role={role} scope={kind}:{request.ScopeId}", ct).ConfigureAwait(false);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);

        return new RoleAssignmentDto(assignment.Id, role.ToString(), kind.ToString(), assignment.ScopeId,
            await names.NameAsync(kind, assignment.ScopeId, ct).ConfigureAwait(false), assignment.ValidFromUtc, assignment.ValidToUtc, true);
    }

    public async Task RevokeAsync(Guid assignmentId, CancellationToken ct)
    {
        var actor = user.RequirePersonId();
        var assignment = await db.RoleAssignments.SingleOrDefaultAsync(a => a.Id == assignmentId, ct).ConfigureAwait(false)
            ?? throw new NotFoundException("Role assignment");
        if (assignment.PersonId == actor)
        {
            throw new ForbiddenException(Permissions.RolesManage);
        }

        var scope = await names.ResolveAsync(assignment.OrganizationId, assignment.ScopeKind, assignment.ScopeId, ct).ConfigureAwait(false);
        await RequireCanManageAsync(assignment.Role, scope, ct).ConfigureAwait(false);

        assignment.Revoke(actor, access.Now);
        await audit.RecordAsync("role.revoked", nameof(ScopedRoleAssignment), assignment.Id,
            $"person={assignment.PersonId} role={assignment.Role} scope={assignment.ScopeKind}:{assignment.ScopeId}", ct).ConfigureAwait(false);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    public async Task GrantBranchAccessAsync(GrantBranchAccessRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var actor = user.RequirePersonId();
        var organizationId = await org.OrganizationIdAsync(ct).ConfigureAwait(false);
        var scope = await names.ResolveAsync(organizationId, ScopeKind.Branch, request.BranchId, ct).ConfigureAwait(false);
        await access.RequireAsync(Permissions.RolesManage, scope, ct).ConfigureAwait(false);
        if (request.PersonId == actor)
        {
            throw new ForbiddenException(Permissions.RolesManage);
        }

        if (await db.BranchAccesses.AnyAsync(b => b.PersonId == request.PersonId && b.BranchId == request.BranchId && b.RevokedAtUtc == null, ct).ConfigureAwait(false))
        {
            return;
        }

        var grant = new BranchAccess(Guid.CreateVersion7(), request.PersonId, request.BranchId, actor, access.Now);
        db.BranchAccesses.Add(grant);
        await audit.RecordAsync("branch_access.granted", nameof(BranchAccess), grant.Id, $"person={request.PersonId} branch={request.BranchId}", ct).ConfigureAwait(false);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    /// <summary>
    /// The caller needs Roles.Manage covering the scope, from a role that may grant <paramref name="role"/>
    /// (for example a BranchAdmin may grant Instructor and EventManager in its branch only).
    /// </summary>
    private async Task RequireCanManageAsync(PermissionRole role, AccessScope scope, CancellationToken ct)
    {
        var profile = await access.ProfileAsync(ct).ConfigureAwait(false);
        var allowed = profile.ValidAssignments(access.Now)
            .Any(a => a.Grants(Permissions.RolesManage, scope, access.Now) && RoleCatalog.CanGrant(a.Role, role));
        if (!allowed)
        {
            throw new ForbiddenException(Permissions.RolesManage);
        }
    }
}
