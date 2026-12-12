using System.Collections.Concurrent;
using ComMP.Application.IdentityAccess;
using ComMP.Domain.People;
using Microsoft.Extensions.Options;

namespace ComMP.Infrastructure.IdentityAccess;

/// <summary>Hosted demo only (D-36): the shared key that opens the demo inbox.</summary>
public sealed class DemoInboxOptions
{
    public const string SectionName = "DemoInbox";

    /// <summary>At least 32 characters, from the server's env file. Never in a client bundle.</summary>
    public string Key { get; set; } = string.Empty;
}

public sealed record DemoInboxEntry(string Contact, string Code, DateTimeOffset SentAt, DateTimeOffset ExpiresAt);

/// <summary>
/// Hosted demo only (D-36): keeps the latest unexpired sign-in code per contact in memory so
/// testers can read it on the key-protected demo inbox. Registered only in the "Demo"
/// environment, never in Development or Production. Codes are not logged.
/// </summary>
public sealed class DemoInboxOtpSender(TimeProvider time, IOptions<AuthOptions> auth) : IOtpSender
{
    private const int MaxEntries = 50;
    private readonly ConcurrentDictionary<string, DemoInboxEntry> _inbox = new(StringComparer.Ordinal);

    public Task SendAsync(ContactKind kind, string contact, string code, CancellationToken ct)
    {
        var now = time.GetUtcNow();
        _inbox[contact] = new DemoInboxEntry(contact, code, now, now.AddMinutes(auth.Value.OtpMinutes));
        foreach (var old in _inbox.Values.OrderByDescending(e => e.SentAt).Skip(MaxEntries))
        {
            _inbox.TryRemove(old.Contact, out _);
        }

        return Task.CompletedTask;
    }

    /// <summary>Unexpired codes, newest first.</summary>
    public IReadOnlyList<DemoInboxEntry> Recent()
    {
        var now = time.GetUtcNow();
        return [.. _inbox.Values.Where(e => e.ExpiresAt > now).OrderByDescending(e => e.SentAt)];
    }
}
