using ComMP.Domain.Common;

namespace ComMP.Domain.IdentityAccess;

/// <summary>
/// Relationship / participation axis (O-2). Grants no permissions.
/// Guest is the absence of an active relationship and has no record. There is no Student type.
/// </summary>
public enum RelationshipType
{
    Attendant = 1,
    Member = 2,
    Volunteer = 3,
}

public enum RelationshipState
{
    Active = 1,
    Paused = 2,
    Ended = 3,
}

/// <summary>A person's relationship with the organization or one of its sub-organizations.</summary>
public sealed class OrganizationMembership : Entity
{
    private OrganizationMembership() { }

    public OrganizationMembership(
        Guid id,
        Guid personId,
        Guid organizationId,
        Guid? subOrganizationId,
        RelationshipType type,
        Guid? defaultBranchId,
        DateTimeOffset startedAtUtc) : base(id)
    {
        PersonId = personId;
        OrganizationId = organizationId;
        SubOrganizationId = subOrganizationId;
        Type = type;
        State = RelationshipState.Active;
        DefaultBranchId = defaultBranchId;
        StartedAtUtc = Guard.Utc(startedAtUtc, nameof(startedAtUtc));
    }

    public Guid PersonId { get; private set; }

    public Guid OrganizationId { get; private set; }

    /// <summary>Set when the relationship is with a sub-organization such as GEA.</summary>
    public Guid? SubOrganizationId { get; private set; }

    public RelationshipType Type { get; private set; }

    public RelationshipState State { get; private set; }

    /// <summary>The one default branch of this membership (ARCHITECTURE §5).</summary>
    public Guid? DefaultBranchId { get; private set; }

    public DateTimeOffset StartedAtUtc { get; private set; }

    public DateTimeOffset? EndedAtUtc { get; private set; }

    public bool IsActive => State == RelationshipState.Active;

    public void ChangeDefaultBranch(Guid branchId) => DefaultBranchId = branchId;

    public void Pause()
    {
        EnsureNotEnded();
        State = RelationshipState.Paused;
    }

    public void Resume()
    {
        EnsureNotEnded();
        State = RelationshipState.Active;
    }

    public void End(DateTimeOffset nowUtc)
    {
        EnsureNotEnded();
        State = RelationshipState.Ended;
        EndedAtUtc = Guard.Utc(nowUtc, nameof(nowUtc));
    }

    private void EnsureNotEnded()
    {
        if (State == RelationshipState.Ended)
        {
            throw new DomainException("relationship_ended", "This relationship has ended.");
        }
    }
}
