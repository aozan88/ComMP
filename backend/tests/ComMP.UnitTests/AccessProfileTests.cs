using ComMP.Domain.Common;
using ComMP.Domain.IdentityAccess;

namespace ComMP.UnitTests;

/// <summary>Pure permission evaluation (O-2, D-13).</summary>
public sealed class AccessProfileTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid Org = Guid.NewGuid();
    private static readonly Guid BranchA = Guid.NewGuid();
    private static readonly Guid BranchB = Guid.NewGuid();
    private static readonly Guid Gea = Guid.NewGuid();
    private static readonly Guid Person = Guid.NewGuid();

    private static ScopedRoleAssignment Assign(PermissionRole role, ScopeKind kind, Guid scopeId, DateTimeOffset? from = null, DateTimeOffset? to = null) =>
        new(Guid.NewGuid(), Person, role, Org, kind, scopeId, from ?? Now.AddDays(-1), to, null);

    [Fact]
    public void No_assignments_means_no_permissions()
    {
        var profile = new AccessProfile(Person, []);
        Assert.All(Permissions.All, p => Assert.False(profile.Has(p, AccessScope.Branch(Org, BranchA), Now)));
    }

    [Fact]
    public void Editor_at_gea_edits_gea_content_but_not_association_content()
    {
        var profile = new AccessProfile(Person, [Assign(PermissionRole.Editor, ScopeKind.SubOrganization, Gea)]);

        Assert.True(profile.Has(Permissions.ContentEdit, AccessScope.SubOrganization(Org, Gea), Now));
        Assert.False(profile.Has(Permissions.ContentEdit, AccessScope.Organization(Org), Now));
        Assert.False(profile.Has(Permissions.ContentEdit, AccessScope.Branch(Org, BranchA), Now));
    }

    [Fact]
    public void Organization_scope_covers_branches_and_sub_organizations()
    {
        var profile = new AccessProfile(Person, [Assign(PermissionRole.Editor, ScopeKind.Organization, Org)]);

        Assert.True(profile.Has(Permissions.ContentEdit, AccessScope.SubOrganization(Org, Gea), Now));
        Assert.True(profile.Has(Permissions.ContentEdit, AccessScope.Branch(Org, BranchB), Now));
        Assert.False(profile.Has(Permissions.ContentEdit, AccessScope.Organization(Guid.NewGuid()), Now));
    }

    [Fact]
    public void Branch_scope_does_not_reach_other_branches()
    {
        var profile = new AccessProfile(Person, [Assign(PermissionRole.BranchAdmin, ScopeKind.Branch, BranchA)]);

        Assert.True(profile.Has(Permissions.PeopleRead, AccessScope.Branch(Org, BranchA), Now));
        Assert.False(profile.Has(Permissions.PeopleRead, AccessScope.Branch(Org, BranchB), Now));
        Assert.False(profile.Has(Permissions.PeopleRead, AccessScope.Organization(Org), Now));
    }

    [Fact]
    public void Validity_period_and_revocation_are_respected()
    {
        var future = Assign(PermissionRole.Finance, ScopeKind.Organization, Org, from: Now.AddDays(1));
        var expired = Assign(PermissionRole.Finance, ScopeKind.Organization, Org, from: Now.AddDays(-10), to: Now.AddDays(-1));
        var revoked = Assign(PermissionRole.Finance, ScopeKind.Organization, Org);
        revoked.Revoke(Guid.NewGuid(), Now.AddMinutes(-1));

        Assert.False(new AccessProfile(Person, [future]).Has(Permissions.FinanceRead, AccessScope.Organization(Org), Now));
        Assert.False(new AccessProfile(Person, [expired]).Has(Permissions.FinanceRead, AccessScope.Organization(Org), Now));
        Assert.False(new AccessProfile(Person, [revoked]).Has(Permissions.FinanceRead, AccessScope.Organization(Org), Now));
    }

    [Fact]
    public void Sysadmin_has_no_people_or_finance_permissions()
    {
        var profile = new AccessProfile(Person, [Assign(PermissionRole.Sysadmin, ScopeKind.Organization, Org)]);
        var scope = AccessScope.Organization(Org);

        Assert.True(profile.Has(Permissions.SystemOperate, scope, Now));
        Assert.False(profile.Has(Permissions.PeopleRead, scope, Now));
        Assert.False(profile.Has(Permissions.PeopleRestrictedNotesRead, scope, Now));
        Assert.False(profile.Has(Permissions.FinanceRead, scope, Now));
    }

    [Fact]
    public void Owner_and_org_admin_are_different_bundles()
    {
        Assert.NotEqual(RoleCatalog.PermissionsOf(PermissionRole.Owner), RoleCatalog.PermissionsOf(PermissionRole.OrgAdmin));
        Assert.True(RoleCatalog.CanGrant(PermissionRole.Owner, PermissionRole.OrgAdmin));
        Assert.False(RoleCatalog.CanGrant(PermissionRole.OrgAdmin, PermissionRole.OrgAdmin));
    }

    [Fact]
    public void Role_scope_rules_are_enforced()
    {
        Assert.Throws<DomainException>(() => Assign(PermissionRole.BranchAdmin, ScopeKind.Organization, Org));
        Assert.Throws<DomainException>(() => Assign(PermissionRole.OrgAdmin, ScopeKind.Branch, BranchA));
    }

    [Fact]
    public void Another_persons_assignments_are_ignored()
    {
        var other = new ScopedRoleAssignment(Guid.NewGuid(), Guid.NewGuid(), PermissionRole.OrgAdmin, Org, ScopeKind.Organization, Org, Now.AddDays(-1), null, null);
        Assert.False(new AccessProfile(Person, [other]).Has(Permissions.PeopleRead, AccessScope.Organization(Org), Now));
    }

    [Fact]
    public void Branch_access_cannot_be_self_granted() =>
        Assert.Throws<DomainException>(() => new BranchAccess(Guid.NewGuid(), Person, BranchA, Person, Now));
}
