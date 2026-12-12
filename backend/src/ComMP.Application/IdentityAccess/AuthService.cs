using ComMP.Application.Audit;
using ComMP.Application.Common;
using ComMP.Domain.IdentityAccess;
using ComMP.Domain.People;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ComMP.Application.IdentityAccess;

public enum ClientKind
{
    Web = 1,
    Mobile = 2,
}

public sealed record SignInResult(string AccessToken, DateTimeOffset AccessTokenExpiresAt, string RefreshToken, DateTimeOffset RefreshTokenExpiresAt);

/// <summary>OTP sign-in with rotating refresh tokens (D-06 and its review safeguards).</summary>
public sealed class AuthService(
    IAppDbContext db,
    ISecretHasher hasher,
    IOtpSender sender,
    IAccessTokenIssuer tokens,
    AuditLog audit,
    IOptions<AuthOptions> options,
    TimeProvider clock)
{
    private const string ContactPurpose = "otp-contact";
    private const string CodePurpose = "otp-code";
    private const string RefreshPurpose = "refresh";

    /// <summary>Always succeeds from the caller's point of view, so it does not reveal whether an account exists.</summary>
    public async Task RequestCodeAsync(string contact, CancellationToken ct)
    {
        (ContactKind kind, string normalized) parsed;
        try
        {
            parsed = ContactPoint.Parse(contact);
        }
        catch (Domain.Common.DomainException)
        {
            return;
        }

        var now = clock.GetUtcNow();
        var contactHash = hasher.Hash(ContactPurpose, parsed.normalized);
        var recent = await db.OtpChallenges.CountAsync(c => c.ContactHash == contactHash && c.CreatedAtUtc > now.AddMinutes(-15), ct).ConfigureAwait(false);
        if (recent >= options.Value.OtpRequestsPer15Minutes)
        {
            return;
        }

        var account = await db.UserAccounts.AsNoTracking()
            .SingleOrDefaultAsync(a => a.LoginContact == parsed.normalized, ct).ConfigureAwait(false);
        if (account is null || !account.IsActive)
        {
            // Record the attempt anyway so the rate limit also applies to unknown contacts.
            db.OtpChallenges.Add(new OtpChallenge(contactHash, hasher.Hash(CodePurpose, hasher.NewToken()), now, TimeSpan.Zero));
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
            return;
        }

        // A new code closes older open codes for the same contact.
        var open = await db.OtpChallenges.Where(c => c.ContactHash == contactHash && c.ConsumedAtUtc == null && c.ExpiresAtUtc > now)
            .ToListAsync(ct).ConfigureAwait(false);
        open.ForEach(c => c.Close(now));

        var code = hasher.NewNumericCode(6);
        db.OtpChallenges.Add(new OtpChallenge(contactHash, hasher.Hash(CodePurpose, contactHash + ":" + code), now, TimeSpan.FromMinutes(options.Value.OtpMinutes)));
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        await sender.SendAsync(parsed.kind, parsed.normalized, code, ct).ConfigureAwait(false);
    }

    public async Task<SignInResult> VerifyCodeAsync(string contact, string code, ClientKind client, CancellationToken ct)
    {
        (ContactKind kind, string normalized) parsed;
        try
        {
            parsed = ContactPoint.Parse(contact);
        }
        catch (Domain.Common.DomainException)
        {
            throw new AuthenticationFailedException();
        }

        var now = clock.GetUtcNow();
        var contactHash = hasher.Hash(ContactPurpose, parsed.normalized);
        var challenge = await db.OtpChallenges
            .Where(c => c.ContactHash == contactHash && c.ConsumedAtUtc == null && c.ExpiresAtUtc > now)
            .OrderByDescending(c => c.CreatedAtUtc)
            .FirstOrDefaultAsync(ct).ConfigureAwait(false);

        var codeHash = hasher.Hash(CodePurpose, contactHash + ":" + (code ?? string.Empty).Trim());
        if (challenge is null || !challenge.TryConsume(codeHash, now, hasher.FixedTimeEquals))
        {
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
            throw new AuthenticationFailedException();
        }

        var account = await db.UserAccounts.SingleOrDefaultAsync(a => a.LoginContact == parsed.normalized, ct).ConfigureAwait(false);
        if (account is null || !account.IsActive)
        {
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
            throw new AuthenticationFailedException();
        }

        account.RecordSignIn(now);
        if (account.ActiveBranchId is null)
        {
            var defaultBranch = await db.Memberships.Where(m => m.PersonId == account.PersonId && m.State == RelationshipState.Active && m.DefaultBranchId != null)
                .OrderBy(m => m.SubOrganizationId != null).Select(m => m.DefaultBranchId).FirstOrDefaultAsync(ct).ConfigureAwait(false);
            if (defaultBranch is not null)
            {
                account.SwitchBranch(defaultBranch.Value);
            }
        }

        var result = Issue(account, Guid.CreateVersion7(), client, now);
        await audit.RecordAsync("auth.signed_in", nameof(UserAccount), account.Id, $"client={client}", ct, account.PersonId).ConfigureAwait(false);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return result;
    }

    public async Task<SignInResult> RefreshAsync(string refreshToken, ClientKind client, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var hash = hasher.Hash(RefreshPurpose, refreshToken ?? string.Empty);
        var token = await db.RefreshTokens.SingleOrDefaultAsync(t => t.TokenHash == hash, ct).ConfigureAwait(false)
            ?? throw new AuthenticationFailedException();

        if (token.ReplacedAtUtc is not null)
        {
            // Reuse of a rotated token: someone else may hold the family. Revoke all of it.
            await RevokeFamilyAsync(token.FamilyId, now, ct).ConfigureAwait(false);
            var personId = await db.UserAccounts.Where(a => a.Id == token.UserAccountId).Select(a => a.PersonId).SingleAsync(ct).ConfigureAwait(false);
            await audit.RecordAsync("auth.refresh_reuse_detected", nameof(UserAccount), token.UserAccountId, null, ct, personId).ConfigureAwait(false);
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
            throw new AuthenticationFailedException();
        }

        if (!token.IsUsable(now))
        {
            throw new AuthenticationFailedException();
        }

        var account = await db.UserAccounts.SingleAsync(a => a.Id == token.UserAccountId, ct).ConfigureAwait(false);
        if (!account.IsActive)
        {
            throw new AuthenticationFailedException();
        }

        token.MarkReplaced(now);
        var result = Issue(account, token.FamilyId, client, now);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return result;
    }

    public async Task SignOutAsync(string? refreshToken, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(refreshToken))
        {
            return;
        }

        var hash = hasher.Hash(RefreshPurpose, refreshToken);
        var token = await db.RefreshTokens.AsNoTracking().SingleOrDefaultAsync(t => t.TokenHash == hash, ct).ConfigureAwait(false);
        if (token is not null)
        {
            await RevokeFamilyAsync(token.FamilyId, clock.GetUtcNow(), ct).ConfigureAwait(false);
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
        }
    }

    private SignInResult Issue(UserAccount account, Guid familyId, ClientKind client, DateTimeOffset now)
    {
        var raw = hasher.NewToken();
        var refresh = new RefreshToken(account.Id, familyId, hasher.Hash(RefreshPurpose, raw), client.ToString().ToLowerInvariant(), now,
            TimeSpan.FromDays(options.Value.RefreshTokenDays));
        db.RefreshTokens.Add(refresh);
        var access = tokens.Issue(account.Id, account.PersonId);
        return new SignInResult(access.Token, access.ExpiresAtUtc, raw, refresh.ExpiresAtUtc);
    }

    private async Task RevokeFamilyAsync(Guid familyId, DateTimeOffset now, CancellationToken ct)
    {
        var family = await db.RefreshTokens.Where(t => t.FamilyId == familyId && t.RevokedAtUtc == null).ToListAsync(ct).ConfigureAwait(false);
        family.ForEach(t => t.Revoke(now));
    }
}
