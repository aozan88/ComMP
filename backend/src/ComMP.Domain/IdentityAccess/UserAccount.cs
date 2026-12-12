using ComMP.Domain.Common;
using ComMP.Domain.People;

namespace ComMP.Domain.IdentityAccess;

public enum AccountStatus
{
    Active = 1,
    Disabled = 2,
}

/// <summary>A login for a person, created only when the person claims an account (D-22).</summary>
public sealed class UserAccount : Entity
{
    private UserAccount() { LoginContact = string.Empty; }

    public UserAccount(Guid id, Guid personId, ContactKind loginKind, string loginContact, DateTimeOffset createdAtUtc) : base(id)
    {
        PersonId = personId;
        LoginKind = loginKind;
        LoginContact = ContactPoint.Normalize(loginKind, loginContact);
        Status = AccountStatus.Active;
        CreatedAtUtc = Guard.Utc(createdAtUtc, nameof(createdAtUtc));
    }

    public Guid PersonId { get; private set; }

    public ContactKind LoginKind { get; private set; }

    /// <summary>Normalized e-mail or phone used to sign in. Unique per account.</summary>
    public string LoginContact { get; private set; }

    public AccountStatus Status { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset? LastSignInAtUtc { get; private set; }

    /// <summary>The branch the user is currently working in. UI context only, never proof of authorization.</summary>
    public Guid? ActiveBranchId { get; private set; }

    public bool IsActive => Status == AccountStatus.Active;

    public void RecordSignIn(DateTimeOffset nowUtc) => LastSignInAtUtc = Guard.Utc(nowUtc, nameof(nowUtc));

    public void SwitchBranch(Guid branchId) => ActiveBranchId = branchId;

    public void Disable() => Status = AccountStatus.Disabled;
}
