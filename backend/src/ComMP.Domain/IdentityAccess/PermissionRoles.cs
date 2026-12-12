using System.Collections.Frozen;

namespace ComMP.Domain.IdentityAccess;

/// <summary>Permission roles (O-2). Each is a bundle of permissions; there is no hierarchy.</summary>
public enum PermissionRole
{
    Instructor = 1,
    Editor = 2,
    EventManager = 3,
    Finance = 4,
    BranchAdmin = 5,
    OrgAdmin = 6,
    Sysadmin = 7,
    Owner = 8,
}

public static class RoleCatalog
{
    private static readonly FrozenDictionary<PermissionRole, FrozenSet<string>> Bundles =
        new Dictionary<PermissionRole, FrozenSet<string>>
        {
            [PermissionRole.Instructor] = Set(
                Permissions.CourseTeach, Permissions.PeopleRead, Permissions.PeopleFollowUpWrite, Permissions.PeopleRestrictedNotesRead),
            [PermissionRole.Editor] = Set(Permissions.ContentEdit, Permissions.ContentPublish),
            [PermissionRole.EventManager] = Set(Permissions.EventManage),
            [PermissionRole.Finance] = Set(Permissions.FinanceRead, Permissions.FinanceManage, Permissions.PeoplePaymentSummaryRead),
            [PermissionRole.BranchAdmin] = Set(
                Permissions.PeopleRead, Permissions.PeopleUpdate, Permissions.PeopleFollowUpWrite, Permissions.PeopleRestrictedNotesRead,
                Permissions.EventManage, Permissions.CourseManage, Permissions.BranchSwitch, Permissions.RolesManage, Permissions.AuditRead),
            [PermissionRole.OrgAdmin] = Set(
                Permissions.OrganizationManage, Permissions.PeopleRead, Permissions.PeopleUpdate, Permissions.PeopleFollowUpWrite,
                Permissions.PeopleRestrictedNotesRead, Permissions.EventManage, Permissions.CourseManage, Permissions.ContentEdit,
                Permissions.ContentPublish, Permissions.BranchSwitch, Permissions.RolesManage, Permissions.AuditRead),
            // O-2: Sysadmin operates the system and gets no automatic access to people or finance records.
            [PermissionRole.Sysadmin] = Set(Permissions.SystemOperate, Permissions.AuditRead),
            // Owner is distinct from OrgAdmin: governance, oversight and role delegation.
            [PermissionRole.Owner] = Set(
                Permissions.OrganizationManage, Permissions.RolesManage, Permissions.AuditRead, Permissions.BranchSwitch,
                Permissions.PeopleRead, Permissions.FinanceRead, Permissions.PeoplePaymentSummaryRead),
        }.ToFrozenDictionary();

    public static IReadOnlySet<string> PermissionsOf(PermissionRole role) => Bundles[role];

    /// <summary>
    /// Which roles a holder of <paramref name="granterRole"/> (with Roles.Manage) may grant.
    /// Nobody may grant a role to themselves; that is checked by the caller.
    /// </summary>
    public static bool CanGrant(PermissionRole granterRole, PermissionRole role) => granterRole switch
    {
        PermissionRole.Owner => role != PermissionRole.Sysadmin,
        PermissionRole.OrgAdmin => role is not (PermissionRole.Owner or PermissionRole.OrgAdmin or PermissionRole.Sysadmin),
        PermissionRole.BranchAdmin => role is PermissionRole.Instructor or PermissionRole.EventManager,
        _ => false,
    };

    /// <summary>Scope kinds a role can be assigned at.</summary>
    public static bool AllowsScope(PermissionRole role, ScopeKind kind) => role switch
    {
        PermissionRole.Owner or PermissionRole.OrgAdmin or PermissionRole.Sysadmin => kind == ScopeKind.Organization,
        PermissionRole.BranchAdmin => kind == ScopeKind.Branch,
        PermissionRole.Finance => kind is ScopeKind.Organization or ScopeKind.SubOrganization,
        PermissionRole.Editor => kind is ScopeKind.Organization or ScopeKind.SubOrganization or ScopeKind.Branch,
        PermissionRole.EventManager => kind is ScopeKind.Organization or ScopeKind.SubOrganization or ScopeKind.Branch or ScopeKind.Event,
        PermissionRole.Instructor => kind is ScopeKind.Branch or ScopeKind.SubOrganization or ScopeKind.Course,
        _ => false,
    };

    private static FrozenSet<string> Set(params string[] permissions) => permissions.ToFrozenSet(StringComparer.Ordinal);
}
