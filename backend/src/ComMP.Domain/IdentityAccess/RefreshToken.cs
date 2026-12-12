using ComMP.Domain.Common;

namespace ComMP.Domain.IdentityAccess;

/// <summary>
/// A rotating refresh token (D-06), stored hashed. Each use replaces it with a new token in the
/// same family; reusing a replaced token revokes the whole family (reuse detection).
/// </summary>
public sealed class RefreshToken : Entity
{
    private RefreshToken() { TokenHash = Client = string.Empty; }

    public RefreshToken(Guid userAccountId, Guid familyId, string tokenHash, string client, DateTimeOffset createdAtUtc, TimeSpan lifetime)
    {
        UserAccountId = userAccountId;
        FamilyId = familyId;
        TokenHash = tokenHash;
        Client = Guard.Required(client, nameof(Client), 16);
        CreatedAtUtc = Guard.Utc(createdAtUtc, nameof(createdAtUtc));
        ExpiresAtUtc = createdAtUtc + lifetime;
    }

    public Guid UserAccountId { get; private set; }

    public Guid FamilyId { get; private set; }

    public string TokenHash { get; private set; }

    /// <summary>web or mobile.</summary>
    public string Client { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset ExpiresAtUtc { get; private set; }

    public DateTimeOffset? ReplacedAtUtc { get; private set; }

    public DateTimeOffset? RevokedAtUtc { get; private set; }

    public bool IsUsable(DateTimeOffset nowUtc) => ReplacedAtUtc is null && RevokedAtUtc is null && nowUtc < ExpiresAtUtc;

    public void MarkReplaced(DateTimeOffset nowUtc) => ReplacedAtUtc = nowUtc;

    public void Revoke(DateTimeOffset nowUtc) => RevokedAtUtc ??= nowUtc;
}
