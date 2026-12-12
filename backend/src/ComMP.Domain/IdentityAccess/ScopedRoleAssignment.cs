using ComMP.Domain.Common;

namespace ComMP.Domain.IdentityAccess;

/// <summary>A permission role held by a person at a scope for a validity period (O-2).</summary>
public sealed class ScopedRoleAssignment : Entity
{
    private ScopedRoleAssignment() { }

    public ScopedRoleAssignment(
        Guid id,
        Guid personId,
        PermissionRole role,
        Guid organizationId,
        ScopeKind scopeKind,
        Guid scopeId,
        DateTimeOffset validFromUtc,
        DateTimeOffset? validToUtc,
        Guid? grantedByPersonId) : base(id)
    {
        if (!RoleCatalog.AllowsScope(role, scopeKind))
        {
            throw new DomainException("invalid_scope", $"{role} cannot be assigned at {scopeKind} scope.");
        }

        if (validToUtc is not null && validToUtc <= validFromUtc)
        {
            throw new DomainException("validation", "The end of the validity period must be after its start.");
        }

        PersonId = personId;
        Role = role;
        OrganizationId = organizationId;
        ScopeKind = scopeKind;
        ScopeId = scopeId;
        ValidFromUtc = Guard.Utc(validFromUtc, nameof(validFromUtc));
        ValidToUtc = validToUtc is null ? null : Guard.Utc(validToUtc.Value, nameof(validToUtc));
        GrantedByPersonId = grantedByPersonId;
    }

    public Guid PersonId { get; private set; }

    public PermissionRole Role { get; private set; }

    public Guid OrganizationId { get; private set; }

    public ScopeKind ScopeKind { get; private set; }

    /// <summary>Id of the organization, branch, sub-organization, course or event.</summary>
    public Guid ScopeId { get; private set; }

    public DateTimeOffset ValidFromUtc { get; private set; }

    public DateTimeOffset? ValidToUtc { get; private set; }

    public Guid? GrantedByPersonId { get; private set; }

    public DateTimeOffset? RevokedAtUtc { get; private set; }

    public Guid? RevokedByPersonId { get; private set; }

    public bool IsValidAt(DateTimeOffset nowUtc) =>
        RevokedAtUtc is null && ValidFromUtc <= nowUtc && (ValidToUtc is null || nowUtc < ValidToUtc);

    /// <summary>Whether this assignment's scope contains <paramref name="target"/>.</summary>
    public bool Covers(AccessScope target) =>
        target.OrganizationId == OrganizationId && ScopeKind switch
        {
            ScopeKind.Organization => ScopeId == OrganizationId,
            ScopeKind.Branch => target.BranchId == ScopeId,
            ScopeKind.SubOrganization => target.SubOrganizationId == ScopeId,
            ScopeKind.Course => target.CourseId == ScopeId,
            ScopeKind.Event => target.EventId == ScopeId,
            _ => false,
        };

    public bool Grants(string permission, AccessScope target, DateTimeOffset nowUtc) =>
        IsValidAt(nowUtc) && RoleCatalog.PermissionsOf(Role).Contains(permission) && Covers(target);

    public void Revoke(Guid byPersonId, DateTimeOffset nowUtc)
    {
        if (RevokedAtUtc is not null)
        {
            throw new DomainException("already_revoked", "This role assignment is already revoked.");
        }

        RevokedAtUtc = Guard.Utc(nowUtc, nameof(nowUtc));
        RevokedByPersonId = byPersonId;
    }
}
