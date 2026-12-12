using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ComMP.Application.Content;
using ComMP.Application.Platform;
using ComMP.Domain.Content;
using ComMP.Domain.Courses;
using ComMP.Domain.Events;
using ComMP.Domain.Finance;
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
public sealed partial class DemoSeeder(CommpDbContext db, IOptions<ProductOptions> product, TimeProvider clock, IObjectStorage storage, ILogger<DemoSeeder> logger)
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

        foreach (var c in seed.Courses)
        {
            var courseId = Id(key, "course", c.Key);
            await AddIfMissing(db.Courses, courseId, () => new Course(courseId, orgId, branches[c.Branch],
                c.SubOrganization is null ? null : subs[c.SubOrganization], c.Title, c.Description, c.Schedule, today.AddDays(c.StartsInDays), null,
                c.Capacity, c.Instructor is null ? null : Id(key, "person", c.Instructor), now), ct).ConfigureAwait(false);
            foreach (var personKey in c.Enrolments)
            {
                var enrolmentId = Id(key, "enrolment", $"{c.Key}:{personKey}");
                await AddIfMissing(db.CourseEnrolments, enrolmentId, () => new CourseEnrolment(enrolmentId, courseId, Id(key, "person", personKey),
                    now.AddDays(-14), c.Instructor is null ? Id(key, "person", personKey) : Id(key, "person", c.Instructor)), ct).ConfigureAwait(false);
            }
        }

        foreach (var e in seed.Events)
        {
            var eventId = Id(key, "event", e.Key);
            if (db.Events.Local.Any(x => x.Id == eventId) || await db.Events.AnyAsync(x => x.Id == eventId, ct).ConfigureAwait(false))
            {
                continue;
            }

            var startsAt = new DateTimeOffset(today.AddDays(e.StartsInDays).ToDateTime(new TimeOnly(e.Hour, 0)), TimeSpan.Zero);
            var ev = new CommunityEvent(eventId, orgId, e.Branch is null ? null : branches[e.Branch], e.SubOrganization is null ? null : subs[e.SubOrganization],
                e.Course is null ? null : Id(key, "course", e.Course), e.Type, e.Title, e.Description, e.Location, startsAt, startsAt.AddHours(e.DurationHours),
                Enum.Parse<EventVisibility>(e.Visibility), Enum.Parse<RegistrationMode>(e.RegistrationMode), e.Capacity, Id(key, "person", e.CreatedBy), now);
            ev.Publish();
            db.Events.Add(ev);
            foreach (var r in e.Registrations)
            {
                var status = Enum.Parse<RegistrationStatus>(r.Status);
                if (status == RegistrationStatus.Confirmed && !ev.TryTakeSeat())
                {
                    status = RegistrationStatus.Waitlisted;
                }

                db.EventRegistrations.Add(new EventRegistration(Id(key, "registration", $"{e.Key}:{r.Person}"), eventId, Id(key, "person", r.Person),
                    status, now, status == RegistrationStatus.Invited ? Id(key, "person", e.CreatedBy) : null));
            }
        }

        if (seed.Finance is { } fin)
        {
            foreach (var a in fin.Accounts)
            {
                var id = Id(key, "account-fin", a.Key);
                await AddIfMissing(db.FinancialAccounts, id, () => new FinancialAccount(id, orgId, a.Name, a.LegalRecipient, a.Currency), ct).ConfigureAwait(false);
            }

            foreach (var p in fin.Purposes)
            {
                var id = Id(key, "purpose", p.Key);
                await AddIfMissing(db.FinancialPurposes, id, () => new FinancialPurpose(id, orgId, p.SubOrganization is null ? null : subs[p.SubOrganization],
                    p.Key, p.Name, Enum.Parse<PurposeCategory>(p.Category), Id(key, "account-fin", p.Account)), ct).ConfigureAwait(false);
            }

            var plans = new Dictionary<string, SeedPlan>(StringComparer.Ordinal);
            foreach (var p in fin.Plans)
            {
                plans[p.Key] = p;
                var id = Id(key, "plan", p.Key);
                await AddIfMissing(db.DuesPlans, id, () => new DuesPlan(id, Id(key, "purpose", p.Purpose), p.Name, p.Amount, p.Currency,
                    Enum.Parse<Recurrence>(p.Recurrence), today.AddYears(-1), null, p.Course is null ? null : Id(key, "course", p.Course)), ct).ConfigureAwait(false);
            }

            foreach (var o in fin.Obligations)
            {
                var id = Id(key, "obligation", o.Key);
                if (db.Obligations.Local.Any(x => x.Id == id) || await db.Obligations.AnyAsync(x => x.Id == id, ct).ConfigureAwait(false))
                {
                    continue;
                }

                var plan = plans[o.Plan];
                var dueOn = today.AddDays(o.DueInDays);
                var obligation = new Obligation(id, orgId, Id(key, "person", o.Person), Id(key, "purpose", plan.Purpose), Id(key, "plan", o.Plan),
                    $"{plan.Name} · {dueOn:yyyy-MM}", plan.Amount, plan.Currency, dueOn, now);
                db.Obligations.Add(obligation);
                if (o.PaidBy is not null)
                {
                    var txId = Id(key, "transaction", o.Key);
                    var paidAt = new DateTimeOffset(dueOn.AddDays(-1).ToDateTime(new TimeOnly(10, 0)), TimeSpan.Zero);
                    db.PaymentTransactions.Add(new PaymentTransaction(txId, orgId, obligation.PersonId, TransactionKind.Payment, Enum.Parse<PaymentMethod>(o.PaidBy),
                        plan.Amount, plan.Currency, paidAt, null, null, null, o.RecordedBy is null ? null : Id(key, "person", o.RecordedBy), $"DEMO-{o.Key}"));
                    db.PaymentAllocations.Add(new PaymentAllocation(Id(key, "allocation", o.Key), txId, id, obligation.Allocate(plan.Amount, plan.Currency)));
                }
            }
        }

        if (seed.Content is { } content)
        {
            foreach (var m in content.Media)
            {
                var id = Id(key, "media", m.Key);

                // Deterministic storage key per seed record; uploads get random keys. The files are written
                // whenever they are missing, so a fresh clone or a cleaned .data folder works with an already
                // seeded database.
                var storageKey = $"seed-{key}-{m.Key}";
                var jpeg = DemoArt.Draw(m.Art, m.Primary, m.Accent);
                if (await storage.GetAsync($"media/public/{storageKey}-public.jpg", ct).ConfigureAwait(false) is null)
                {
                    await storage.PutAsync($"media/original/{storageKey}", jpeg, "image/jpeg", ct).ConfigureAwait(false);
                    await storage.PutAsync($"media/public/{storageKey}-public.jpg", jpeg, "image/jpeg", ct).ConfigureAwait(false);
                }

                if (db.MediaAssets.Local.Any(x => x.Id == id) || await db.MediaAssets.AnyAsync(x => x.Id == id, ct).ConfigureAwait(false))
                {
                    continue;
                }

                var rights = new MediaRights(m.Creator, Enum.Parse<LicenceBasis>(m.Licence), m.LicenceDetail,
                    m.AllowedChannels.Select(Enum.Parse<Channel>).ToList(), m.ReviewInDays is { } days ? today.AddDays(days) : null, m.EvidenceReference);
                db.MediaAssets.Add(new MediaAsset(id, orgId, storageKey, "image/jpeg", 1600, 1200, jpeg.Length, m.AltText, rights, null, now));
            }

            foreach (var c in content.Items)
            {
                var id = Id(key, "content", c.Key);
                if (db.ContentItems.Local.Any(x => x.Id == id) || await db.ContentItems.AnyAsync(x => x.Id == id, ct).ConfigureAwait(false))
                {
                    continue;
                }

                var author = Id(key, "person", c.CreatedBy);
                var channels = c.Channels.Select(Enum.Parse<Channel>).ToList();
                var item = new ContentItem(id, orgId, new ContentFields(Enum.Parse<ContentKind>(c.Kind), c.SubOrganization is null ? null : subs[c.SubOrganization],
                    c.Title, c.Body, c.Language, c.Category, c.Quote, c.QuoteAuthor, c.SourceCredit, Enum.Parse<LicenceBasis>(c.TextLicence), c.CtaLabel, c.CtaUrl,
                    c.Event is null ? null : Id(key, "event", c.Event), c.Image is null ? null : Id(key, "media", c.Image), channels, null, null), author, now);
                db.ContentItems.Add(item);
                if (c.Published)
                {
                    item.Publish(author, now);
                    foreach (var ch in channels.Where(x => x is Channel.App or Channel.Website))
                    {
                        db.PublicationRecords.Add(new PublicationRecord(Id(key, "publication", $"{c.Key}:{ch}"), id, ch, PublicationMethod.Native, author, now, null));
                    }
                }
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
