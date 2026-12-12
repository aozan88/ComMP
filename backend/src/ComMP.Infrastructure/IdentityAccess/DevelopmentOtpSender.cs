using System.Collections.Concurrent;
using ComMP.Application.IdentityAccess;
using ComMP.Domain.People;

namespace ComMP.Infrastructure.IdentityAccess;

/// <summary>
/// Development only (D-06): writes the code to the console, never to the structured log, and
/// keeps the latest code per contact in memory for the Development-only dev inbox endpoint.
/// It is registered only when the environment is Development.
/// </summary>
public sealed class DevelopmentOtpSender : IOtpSender
{
    private readonly ConcurrentDictionary<string, (string Code, DateTimeOffset SentAt)> _inbox = new(StringComparer.Ordinal);

    public Task SendAsync(ContactKind kind, string contact, string code, CancellationToken ct)
    {
        _inbox[contact] = (code, DateTimeOffset.UtcNow);
        Console.WriteLine($"[DEV OTP] {contact}: {code}");
        return Task.CompletedTask;
    }

    public (string Code, DateTimeOffset SentAt)? Latest(string normalizedContact) =>
        _inbox.TryGetValue(normalizedContact, out var entry) ? entry : null;
}

/// <summary>Outside Development no provider exists yet (Phase 2): codes are not sent anywhere.</summary>
internal sealed class UnconfiguredOtpSender : IOtpSender
{
    public Task SendAsync(ContactKind kind, string contact, string code, CancellationToken ct) =>
        throw new InvalidOperationException("No OTP provider is configured for this environment.");
}
