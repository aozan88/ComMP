namespace ComMP.Domain.IdentityAccess;

public enum ScopeKind
{
    Organization = 1,
    Branch = 2,
    SubOrganization = 3,
    Course = 4,
    Event = 5,
}

/// <summary>
/// Where a resource lives. A permission check asks whether any assignment's scope covers it.
/// </summary>
public sealed record AccessScope(
    Guid OrganizationId,
    Guid? BranchId = null,
    Guid? SubOrganizationId = null,
    Guid? CourseId = null,
    Guid? EventId = null)
{
    public static AccessScope Organization(Guid organizationId) => new(organizationId);

    public static AccessScope Branch(Guid organizationId, Guid branchId) => new(organizationId, BranchId: branchId);

    public static AccessScope SubOrganization(Guid organizationId, Guid subOrganizationId) =>
        new(organizationId, SubOrganizationId: subOrganizationId);
}
