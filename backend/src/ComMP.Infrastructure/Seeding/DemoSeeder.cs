using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ComMP.Application.Platform;
using ComMP.Domain.IdentityAccess;
using ComMP.Domain.Organization;
using ComMP.Domain.People;
using ComMP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ComMP.Infrastructure.Seeding;

/// <summary>
/// Loads the product's synthetic demo data. Deterministic ids make it safe to re-run: rows that
/// already exist are left as they are.
/// </summary>
public sealed partial class DemoSeeder(CommpDbContext db, IOptions<ProductOptions> product, TimeProvider clock, ILogger<DemoSeeder> logger)
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip };

    public async Task SeedAsync(string seedFile, CancellationToken ct)
    {
        var seed = JsonSerializer.Deserialize<SeedFile>(await File.ReadAllTextAsync(seedFile, ct).ConfigureAwait(false), Json)
            ?? throw new InvalidOperationException($"Empty seed file {seedFile}.");
        var key = product.Value.Key;
        var now = clock.GetUtcNow();

        var orgId = Id(key, "organization", seed.Organization.Slug);
        if (await db.Organizations.AnyAsync(o => o.Id != orgId, ct).ConfigureAwait(false))
        {
            throw new InvalidOperationException("This database already holds another organization.");
        }

        await AddIfMissing(db.Organizations, orgId, () => new OrganizationUnit(orgId, seed.Organization.Name, seed.Organization.Slug, seed.Organization.TimeZone), ct).ConfigureAwait(false);

        var branches = new Dictionary<string, Guid>(StringComparer.Ordinal);
        foreach (var b in seed.Branches)
        {
            var id = branches[b.Key] = Id(key, "branch", b.Key);
            await AddIfMissing(db.Branches, id, () => new Branch(id, orgId, b.Name, b.Key, b.City), ct).ConfigureAwait(false);
        }

        var subs = new Dictionary<string, Guid>(StringComparer.Ordinal);
        foreach (var s in seed.SubOrganizations)
        {
            var id = subs[s.Key] = Id(key, "suborg", s.Key);
            await AddIfMissing(db.SubOrganizations, id, () => new SubOrganization(id, orgId, s.Name, s.Key), ct).ConfigureAwait(false);
        }

        foreach (var p in seed.People)
        {
            var personId = Id(key, "person", p.Key);
            await AddIfMissing(db.People, personId, () =>
            {
                var person = new Person(personId, p.GivenName, p.FamilyName, p.Language, now);
                if (p.Email is not null)
                {
                    person.AddContact(ContactKind.Email, p.Email, isPrimary: true);
                }

                if (p.Phone is not null)
                {
                    person.AddContact(ContactKind.Phone, p.Phone, isPrimary: p.Email is null);
                }

                if (p.RegisteredBranch is not null)
                {
                    person.RegisterAt(branches[p.RegisteredBranch]);
                }

                if (p.Source is not null || p.Responsible is not null)
                {
                    person.UpdateTracking(p.Source, DateOnly.FromDateTime(now.UtcDateTime).AddDays(-60),
                        p.Responsible is null ? null : Id(key, "person", p.Responsible), null);
                }

                return person;
            }, ct).ConfigureAwait(false);

            if (p.Account)
            {
                var accountId = Id(key, "account", p.Key);
                var (kind, login) = p.Email is not null ? (ContactKind.Email, p.Email) : (ContactKind.Phone, p.Phone!);
                await AddIfMissing(db.UserAccounts, accountId, () => new UserAccount(accountId, personId, kind, login, now), ct).ConfigureAwait(false);
            }

            foreach (var r in p.Relationships)
            {
                var id = Id(key, "membership", $"{p.Key}:{r.Type}:{r.SubOrganization}");
                await AddIfMissing(db.Memberships, id, () => new OrganizationMembership(
                    id, personId, orgId, r.SubOrganization is null ? null : subs[r.SubOrganization],
                    Enum.Parse<RelationshipType>(r.Type), r.DefaultBranch is null ? null : branches[r.DefaultBranch], now), ct).ConfigureAwait(false);
            }

            foreach (var r in p.Roles)
            {
                var scope = Enum.Parse<ScopeKind>(r.Scope);
                var scopeId = scope switch
                {
                    ScopeKind.Organization => orgId,
                    ScopeKind.Branch => branches[r.ScopeKey!],
                    ScopeKind.SubOrganization => subs[r.ScopeKey!],
                    _ => throw new InvalidOperationException($"Seed scope {scope} is not supported."),
                };
                var id = Id(key, "role", $"{p.Key}:{r.Role}:{r.Scope}:{r.ScopeKey}");
                await AddIfMissing(db.RoleAssignments, id, () => new ScopedRoleAssignment(
                    id, personId, Enum.Parse<PermissionRole>(r.Role), orgId, scope, scopeId, now.AddDays(-1), null, null), ct).ConfigureAwait(false);
            }
        }

        // Follow-ups after all people exist (authors and responsible staff are people too).
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        foreach (var p in seed.People)
        {
            var personId = Id(key, "person", p.Key);
            for (var i = 0; i < p.FollowUps.Count; i++)
            {
                var f = p.FollowUps[i];
                var id = Id(key, "followup", $"{p.Key}:{i}");
                if (db.FollowUps.Local.Any(e => e.Id == id) || await db.FollowUps.AnyAsync(e => e.Id == id, ct).ConfigureAwait(false))
                {
                    continue;
                }

                var contacted = today.AddDays(-f.DaysAgo);
                var followUp = new FollowUp(id, personId, Id(key, "person", f.Author), branches.Values.FirstOrDefault(),
                    now.AddDays(-f.DaysAgo), contacted, f.Engagement, f.ParticipationTendency, f.DevelopmentStage, f.Action,
                    f.Observations, f.NextInDays is { } n ? contacted.AddDays(n) : null, f.Summary, f.PrivateNote);
                db.FollowUps.Add(followUp);
                var person = db.People.Local.FirstOrDefault(x => x.Id == personId)
                    ?? await db.People.SingleAsync(x => x.Id == personId, ct).ConfigureAwait(false);
                person.ApplyFollowUp(followUp);
            }
        }

        var added = db.ChangeTracker.Entries().Count(e => e.State == EntityState.Added);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        LogSeeded(logger, product.Value.ProductId, added);
    }

    /// <summary>A stable id for a seed record: the same key gives the same id on every run.</summary>
    public static Guid Id(string product, string kind, string key)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(string.Create(CultureInfo.InvariantCulture, $"commp-seed:{product}:{kind}:{key}")));
        var bytes = hash[..16];
        bytes[7] = (byte)((bytes[7] & 0x0F) | 0x80); // version 8 (custom), see RFC 9562
        bytes[8] = (byte)((bytes[8] & 0x3F) | 0x80); // variant
        return new Guid(bytes);
    }

    private static async Task AddIfMissing<T>(DbSet<T> set, Guid id, Func<T> create, CancellationToken ct)
        where T : Domain.Common.Entity
    {
        if (set.Local.Any(e => e.Id == id) || await set.AnyAsync(e => e.Id == id, ct).ConfigureAwait(false))
        {
            return;
        }

        set.Add(create());
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Seeded {ProductId}: {Added} new row(s)")]
    private static partial void LogSeeded(ILogger logger, string productId, int added);
}
