namespace ComMP.Domain.IdentityAccess;

/// <summary>
/// Everything that decides what one person may do: their role assignments. Relationships are
/// deliberately not an input (O-2). Built per request; evaluation is pure and testable.
/// </summary>
public sealed class AccessProfile(Guid personId, IReadOnlyList<ScopedRoleAssignment> assignments)
{
    public Guid PersonId { get; } = personId;

    public IReadOnlyList<ScopedRoleAssignment> Assignments { get; } = assignments;

    public bool Has(string permission, AccessScope target, DateTimeOffset nowUtc) =>
        Assignments.Any(a => a.PersonId == PersonId && a.Grants(permission, target, nowUtc));

    public IEnumerable<ScopedRoleAssignment> ValidAssignments(DateTimeOffset nowUtc) =>
        Assignments.Where(a => a.PersonId == PersonId && a.IsValidAt(nowUtc));

    /// <summary>True if the person holds <paramref name="permission"/> anywhere in the organization.</summary>
    public bool HasAnywhere(string permission, DateTimeOffset nowUtc) =>
        ValidAssignments(nowUtc).Any(a => RoleCatalog.PermissionsOf(a.Role).Contains(permission));
}
