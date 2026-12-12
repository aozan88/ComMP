using ComMP.Domain.Common;

namespace ComMP.Domain.IdentityAccess;

/// <summary>Access to a branch beyond the membership's default branch. Grants no permissions by itself.</summary>
public sealed class BranchAccess : Entity
{
    private BranchAccess() { }

    public BranchAccess(Guid id, Guid personId, Guid branchId, Guid grantedByPersonId, DateTimeOffset grantedAtUtc) : base(id)
    {
        if (personId == grantedByPersonId)
        {
            throw new DomainException("self_grant", "A user cannot grant themselves branch access.");
        }

        PersonId = personId;
        BranchId = branchId;
        GrantedByPersonId = grantedByPersonId;
        GrantedAtUtc = Guard.Utc(grantedAtUtc, nameof(grantedAtUtc));
    }

    public Guid PersonId { get; private set; }

    public Guid BranchId { get; private set; }

    public Guid GrantedByPersonId { get; private set; }

    public DateTimeOffset GrantedAtUtc { get; private set; }

    public DateTimeOffset? RevokedAtUtc { get; private set; }

    public void Revoke(DateTimeOffset nowUtc) => RevokedAtUtc ??= Guard.Utc(nowUtc, nameof(nowUtc));
}
