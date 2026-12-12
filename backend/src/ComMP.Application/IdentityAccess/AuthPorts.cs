using ComMP.Domain.People;

namespace ComMP.Application.IdentityAccess;

/// <summary>Delivers sign-in codes. Development writes to the console; real providers arrive in Phase 2.</summary>
public interface IOtpSender
{
    Task SendAsync(ContactKind kind, string contact, string code, CancellationToken ct);
}

/// <summary>Keyed hashing for OTPs, contacts and refresh tokens; comparison in constant time.</summary>
public interface ISecretHasher
{
    string Hash(string purpose, string value);

    bool FixedTimeEquals(string a, string b);

    /// <summary>A random URL-safe token with at least 256 bits of entropy.</summary>
    string NewToken();

    /// <summary>A random numeric code of the given length.</summary>
    string NewNumericCode(int digits);
}

public sealed record AccessToken(string Token, DateTimeOffset ExpiresAtUtc);

public interface IAccessTokenIssuer
{
    AccessToken Issue(Guid userAccountId, Guid personId);
}
