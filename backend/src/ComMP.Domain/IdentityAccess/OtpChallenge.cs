using ComMP.Domain.Common;

namespace ComMP.Domain.IdentityAccess;

/// <summary>
/// A one-time sign-in code (D-06): stored only as a keyed hash, short-lived, single use,
/// with a limited number of attempts.
/// </summary>
public sealed class OtpChallenge : Entity
{
    public const int MaxAttempts = 5;

    private OtpChallenge() { ContactHash = CodeHash = string.Empty; }

    public OtpChallenge(string contactHash, string codeHash, DateTimeOffset createdAtUtc, TimeSpan lifetime)
    {
        ContactHash = contactHash;
        CodeHash = codeHash;
        CreatedAtUtc = Guard.Utc(createdAtUtc, nameof(createdAtUtc));
        ExpiresAtUtc = createdAtUtc + lifetime;
    }

    /// <summary>Keyed hash of the normalized contact, so the table does not list who tried to sign in.</summary>
    public string ContactHash { get; private set; }

    public string CodeHash { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset ExpiresAtUtc { get; private set; }

    public int FailedAttempts { get; private set; }

    public DateTimeOffset? ConsumedAtUtc { get; private set; }

    public bool IsOpen(DateTimeOffset nowUtc) => ConsumedAtUtc is null && nowUtc < ExpiresAtUtc && FailedAttempts < MaxAttempts;

    /// <summary>Checks a code hash; consumes the challenge on success, counts a failure otherwise.</summary>
    public bool TryConsume(string codeHash, DateTimeOffset nowUtc, Func<string, string, bool> fixedTimeEquals)
    {
        ArgumentNullException.ThrowIfNull(fixedTimeEquals);
        if (!IsOpen(nowUtc))
        {
            return false;
        }

        if (!fixedTimeEquals(codeHash, CodeHash))
        {
            FailedAttempts++;
            return false;
        }

        ConsumedAtUtc = nowUtc;
        return true;
    }

    public void Close(DateTimeOffset nowUtc) => ConsumedAtUtc ??= nowUtc;
}
