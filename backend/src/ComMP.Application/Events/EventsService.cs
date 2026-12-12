using ComMP.Application.Audit;
using ComMP.Application.Common;
using ComMP.Application.IdentityAccess;
using ComMP.Application.Organization;
using ComMP.Application.People;
using ComMP.Application.Platform;
using ComMP.Domain.Common;
using ComMP.Domain.Events;
using ComMP.Domain.IdentityAccess;
using ComMP.Domain.People;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ComMP.Application.Events;

/// <summary>
/// Events and registrations (EVT-01…05, Milestone 3). Visibility decides who sees an event,
/// registration mode decides how they join; capacity is enforced with the event's concurrency token.
/// </summary>
public sealed class EventsService(
    IAppDbContext db,
    ICurrentUser user,
    AccessService access,
    OrganizationContext org,
    AuditLog audit,
    IOptions<FollowUpOptions> followUp,
    IOptions<ProductOptions> product)
{
    /// <summary>EVT-01 event types. Labels live in the clients' translations.</summary>
    public static readonly IReadOnlyList<string> Types =
        ["seminar", "workshop", "debate", "trip", "camp", "concert", "exhibition", "sports", "training", "custom"];

    public static AccessScope ScopeOf(CommunityEvent e) => new(e.OrganizationId, e.BranchId, e.SubOrganizationId, e.CourseId, e.Id);

    // ---------- Viewer side (guests, members, staff) ----------

    /// <summary>Published, upcoming events the caller may see. Anonymous callers see public events only.</summary>
    public async Task<IReadOnlyList<EventDto>> VisibleAsync(bool includePast, CancellationToken ct)
    {
        var since = includePast ? DateTimeOffset.MinValue : access.Now.AddHours(-12);
        var events = await db.Events.AsNoTracking()
            .Where(e => e.Status == EventStatus.Published && (e.EndsAtUtc ?? e.StartsAtUtc) >= since)
            .OrderBy(e => e.StartsAtUtc).Take(200).ToListAsync(ct).ConfigureAwait(false);
        var viewer = await ViewerAsync(ct).ConfigureAwait(false);
        var visible = events.Where(e => viewer.CanSee(e)).ToList();
        return await ToDtosAsync(visible, viewer.Registrations, ct).ConfigureAwait(false);
    }

    public async Task<EventDto> GetAsync(Guid eventId, CancellationToken ct)
    {
        var e = await db.Events.AsNoTracking().SingleOrDefaultAsync(x => x.Id == eventId, ct).ConfigureAwait(false);
        var viewer = await ViewerAsync(ct).ConfigureAwait(false);
        if (e is null || !(viewer.CanSee(e) && e.Status != EventStatus.Draft || viewer.Manages(e)))
        {
            throw new NotFoundException("Event");
        }

        return (await ToDtosAsync([e], viewer.Registrations, ct).ConfigureAwait(false))[0];
    }

    /// <summary>The signed-in person joins or asks to join (EVT-03), or accepts an invitation.</summary>
    public async Task<MyRegistrationDto> RegisterAsync(Guid eventId, CancellationToken ct)
    {
        var personId = user.RequirePersonId();
        return await WithConcurrencyRetryAsync(async () =>
        {
            var e = await db.Events.SingleOrDefaultAsync(x => x.Id == eventId, ct).ConfigureAwait(false);
            var viewer = await ViewerAsync(ct).ConfigureAwait(false);
            if (e is null || e.Status != EventStatus.Published || !viewer.CanSee(e))
            {
                throw new NotFoundException("Event");
            }

            var now = access.Now;
            var registration = await db.EventRegistrations.SingleOrDefaultAsync(r => r.EventId == eventId && r.PersonId == personId, ct).ConfigureAwait(false);
            if (registration is { IsActive: true })
            {
                throw new DomainException("conflict", "You are already registered for this event.");
            }

            if (registration is { Status: RegistrationStatus.Declined })
            {
                throw new DomainException("conflict", "The organizers declined this registration.");
            }

            var invited = registration is { Status: RegistrationStatus.Invited };
            RegistrationStatus status;
            if (invited)
            {
                status = e.TryTakeSeat() ? RegistrationStatus.Confirmed : RegistrationStatus.Waitlisted;
            }
            else
            {
                status = e.RegistrationMode switch
                {
                    RegistrationMode.InviteOnly => throw new DomainException("not_eligible", "This event is by invitation only."),
                    RegistrationMode.MemberOnly when !viewer.IsMember => throw new DomainException("not_eligible", "This event is for members only."),
                    RegistrationMode.RequestApproval => RegistrationStatus.Requested,
                    _ when e.Visibility == EventVisibility.Referral => throw new DomainException("not_eligible", "This event needs an invitation or a referral."),
                    _ => e.TryTakeSeat() ? RegistrationStatus.Confirmed : RegistrationStatus.Waitlisted,
                };
            }

            if (registration is null)
            {
                registration = new EventRegistration(Guid.CreateVersion7(), eventId, personId, status, now);
                db.EventRegistrations.Add(registration);
            }
            else
            {
                registration.MoveTo(status, now);
            }

            await audit.RecordAsync(invited ? "event.invitation.accepted" : "event.registered", "Event", eventId, $"status={status}", ct).ConfigureAwait(false);
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
            return new MyRegistrationDto(registration.Id, status.ToString(),
                (await ToDtosAsync([e], new Dictionary<Guid, RegistrationStatus> { [e.Id] = status }, ct).ConfigureAwait(false))[0]);
        }, ct).ConfigureAwait(false);
    }

    /// <summary>The person cancels their own registration; the first on the waitlist moves up.</summary>
    public async Task CancelMineAsync(Guid eventId, CancellationToken ct)
    {
        var personId = user.RequirePersonId();
        await WithConcurrencyRetryAsync(async () =>
        {
            var registration = await db.EventRegistrations.SingleOrDefaultAsync(r => r.EventId == eventId && r.PersonId == personId, ct).ConfigureAwait(false);
            if (registration is not { IsActive: true } and not { Status: RegistrationStatus.Invited })
            {
                throw new NotFoundException("Registration");
            }

            var e = await db.Events.SingleAsync(x => x.Id == eventId, ct).ConfigureAwait(false);
            await LeaveAsync(e, registration, RegistrationStatus.Cancelled, null, ct).ConfigureAwait(false);
            await audit.RecordAsync("event.registration.cancelled", "Event", eventId, null, ct).ConfigureAwait(false);
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
            return true;
        }, ct).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<MyRegistrationDto>> MineAsync(CancellationToken ct)
    {
        var personId = user.RequirePersonId();
        var rows = await db.EventRegistrations.AsNoTracking().Where(r => r.PersonId == personId)
            .Join(db.Events.AsNoTracking().Where(e => e.Status != EventStatus.Draft), r => r.EventId, e => e.Id, (r, e) => new { r, e })
            .OrderBy(x => x.e.StartsAtUtc).ToListAsync(ct).ConfigureAwait(false);
        var statuses = rows.ToDictionary(x => x.e.Id, x => x.r.Status);
        var dtos = await ToDtosAsync(rows.Select(x => x.e).ToList(), statuses, ct).ConfigureAwait(false);
        return rows.Select((x, i) => new MyRegistrationDto(x.r.Id, x.r.Status.ToString(), dtos[i])).ToList();
    }

    /// <summary>
    /// A guest without an account asks to attend a public event. A lead is registered at the event's
    /// branch and the request waits for staff. The answer never says whether the contact was known.
    /// </summary>
    public async Task<GuestEventRequestAccepted> GuestRequestAsync(Guid eventId, GuestEventRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var e = await db.Events.AsNoTracking().SingleOrDefaultAsync(x => x.Id == eventId, ct).ConfigureAwait(false);
        if (e is null || e.Status != EventStatus.Published || e.Visibility != EventVisibility.Public
            || e.RegistrationMode is RegistrationMode.InviteOnly or RegistrationMode.MemberOnly)
        {
            throw new NotFoundException("Event");
        }

        if (!request.PrivacyNoticeAcknowledged)
        {
            throw new DomainException("validation", "Please confirm that you have read the privacy notice.");
        }

        if (string.IsNullOrWhiteSpace(request.Email) && string.IsNullOrWhiteSpace(request.Phone))
        {
            throw new DomainException("validation", "Give an e-mail address or a phone number.");
        }

        var now = access.Now;
        var organizationId = await org.OrganizationIdAsync(ct).ConfigureAwait(false);
        var branchId = e.BranchId ?? await db.Branches.Where(b => b.OrganizationId == organizationId).OrderBy(b => b.Name)
            .Select(b => (Guid?)b.Id).FirstOrDefaultAsync(ct).ConfigureAwait(false);
        var language = product.Value.DefaultCulture;
        var person = new Person(Guid.CreateVersion7(), request.GivenName, request.FamilyName, language, now);
        if (branchId is { } b)
        {
            person.RegisterAt(b);
        }

        if (!string.IsNullOrWhiteSpace(request.Email))
        {
            person.AddContact(ContactKind.Email, request.Email, isPrimary: true);
        }

        if (!string.IsNullOrWhiteSpace(request.Phone))
        {
            person.AddContact(ContactKind.Phone, request.Phone, isPrimary: string.IsNullOrWhiteSpace(request.Email));
        }

        person.UpdateTracking($"event:{e.Type}", DateOnly.FromDateTime(now.UtcDateTime), null, null);
        db.People.Add(person);
        db.PrivacyNoticeAcknowledgements.Add(new PrivacyNoticeAcknowledgement(person.Id, followUp.Value.PrivacyNoticeVersion, language, now, person.Id));
        db.EventRegistrations.Add(new EventRegistration(Guid.CreateVersion7(), e.Id, person.Id, RegistrationStatus.Requested, now));
        await audit.RecordAsync("event.guest.requested", "Event", e.Id, $"person={person.Id}", ct, actorPersonId: person.Id).ConfigureAwait(false);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return new GuestEventRequestAccepted("received");
    }

    // ---------- Staff side ----------

    public async Task<IReadOnlyList<EventDto>> ManagedAsync(CancellationToken ct)
    {
        var profile = await access.ProfileAsync(ct).ConfigureAwait(false);
        if (!profile.HasAnywhere(Permissions.EventManage, access.Now))
        {
            throw new ForbiddenException(Permissions.EventManage);
        }

        var events = await db.Events.AsNoTracking().OrderByDescending(e => e.StartsAtUtc).Take(500).ToListAsync(ct).ConfigureAwait(false);
        var mine = events.Where(e => profile.Has(Permissions.EventManage, ScopeOf(e), access.Now)).ToList();
        return await ToDtosAsync(mine, new Dictionary<Guid, RegistrationStatus>(), ct).ConfigureAwait(false);
    }

    public async Task<EventDto> CreateAsync(SaveEventRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var organizationId = await org.OrganizationIdAsync(ct).ConfigureAwait(false);
        await ValidatePlacementAsync(organizationId, request, ct).ConfigureAwait(false);
        var id = Guid.CreateVersion7();
        var scope = new AccessScope(organizationId, request.BranchId, request.SubOrganizationId, request.CourseId, id);
        await access.RequireAsync(Permissions.EventManage, scope, ct).ConfigureAwait(false);

        var e = new CommunityEvent(id, organizationId, request.BranchId, request.SubOrganizationId, request.CourseId, CheckType(request.Type),
            request.Title, request.Description, request.Location, request.StartsAtUtc, request.EndsAtUtc, Parse<EventVisibility>(request.Visibility),
            Parse<RegistrationMode>(request.RegistrationMode), request.Capacity, user.RequirePersonId(), access.Now);
        if (request.Publish)
        {
            e.Publish();
        }

        db.Events.Add(e);
        await audit.RecordAsync("event.created", "Event", e.Id, $"status={e.Status}", ct).ConfigureAwait(false);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return (await ToDtosAsync([e], new Dictionary<Guid, RegistrationStatus>(), ct).ConfigureAwait(false))[0];
    }

    public async Task<EventDto> UpdateAsync(Guid eventId, SaveEventRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        return await WithConcurrencyRetryAsync(async () =>
        {
            var e = await ManagedEventAsync(eventId, ct).ConfigureAwait(false);
            e.Update(CheckType(request.Type), request.Title, request.Description, request.Location, request.StartsAtUtc, request.EndsAtUtc,
                Parse<EventVisibility>(request.Visibility), Parse<RegistrationMode>(request.RegistrationMode), request.Capacity);
            if (request.Publish)
            {
                e.Publish();
            }

            await PromoteWaitlistAsync(e, ct).ConfigureAwait(false);
            await audit.RecordAsync("event.updated", "Event", e.Id, $"status={e.Status}", ct).ConfigureAwait(false);
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
            return (await ToDtosAsync([e], new Dictionary<Guid, RegistrationStatus>(), ct).ConfigureAwait(false))[0];
        }, ct).ConfigureAwait(false);
    }

    public async Task CancelEventAsync(Guid eventId, CancellationToken ct)
    {
        var e = await ManagedEventAsync(eventId, ct).ConfigureAwait(false);
        e.Cancel();
        await audit.RecordAsync("event.cancelled", "Event", e.Id, null, ct).ConfigureAwait(false);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<RegistrationDto>> RegistrationsAsync(Guid eventId, CancellationToken ct)
    {
        await ManagedEventAsync(eventId, ct).ConfigureAwait(false);
        var rows = await db.EventRegistrations.AsNoTracking().Where(r => r.EventId == eventId)
            .OrderBy(r => r.Status).ThenBy(r => r.UpdatedAtUtc)
            .Select(r => new
            {
                r,
                Name = db.People.Where(p => p.Id == r.PersonId).Select(p => p.GivenName + " " + p.FamilyName).FirstOrDefault(),
                Relationships = db.Memberships.Where(m => m.PersonId == r.PersonId && m.State != RelationshipState.Ended).Select(m => m.Type).ToList(),
            })
            .ToListAsync(ct).ConfigureAwait(false);
        return rows.Select(x => new RegistrationDto(x.r.Id, x.r.PersonId, x.Name ?? string.Empty, x.r.Status.ToString(), x.r.CreatedAtUtc,
            x.r.UpdatedAtUtc, x.Relationships.Select(t => t.ToString()).Distinct().ToList())).ToList();
    }

    /// <summary>
    /// Confirms a request or waitlisted registration (waitlists it when the event is full). Optionally
    /// starts a relationship (Attendant or Member) for a guest: that needs People.Update at the branch.
    /// </summary>
    public async Task<RegistrationDto> ApproveAsync(Guid eventId, Guid registrationId, ApproveRegistrationRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        return await WithConcurrencyRetryAsync(async () =>
        {
            var e = await ManagedEventAsync(eventId, ct).ConfigureAwait(false);
            var r = await RegistrationAsync(eventId, registrationId, ct).ConfigureAwait(false);
            if (r.Status is not (RegistrationStatus.Requested or RegistrationStatus.Waitlisted or RegistrationStatus.Declined))
            {
                throw new DomainException("conflict", $"A {r.Status} registration cannot be approved.");
            }

            var now = access.Now;
            r.MoveTo(e.TryTakeSeat() ? RegistrationStatus.Confirmed : RegistrationStatus.Waitlisted, now, user.RequirePersonId());
            if (!string.IsNullOrWhiteSpace(request.GrantRelationship))
            {
                await StartRelationshipAsync(e, r.PersonId, request.GrantRelationship, ct).ConfigureAwait(false);
            }

            await audit.RecordAsync("event.registration.approved", "Event", eventId, $"registration={r.Id} status={r.Status}", ct).ConfigureAwait(false);
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
            return (await RegistrationsAsync(eventId, ct).ConfigureAwait(false)).First(x => x.Id == r.Id);
        }, ct).ConfigureAwait(false);
    }

    public async Task<RegistrationDto> DeclineAsync(Guid eventId, Guid registrationId, CancellationToken ct)
    {
        return await WithConcurrencyRetryAsync(async () =>
        {
            var e = await ManagedEventAsync(eventId, ct).ConfigureAwait(false);
            var r = await RegistrationAsync(eventId, registrationId, ct).ConfigureAwait(false);
            await LeaveAsync(e, r, RegistrationStatus.Declined, user.RequirePersonId(), ct).ConfigureAwait(false);
            await audit.RecordAsync("event.registration.declined", "Event", eventId, $"registration={r.Id}", ct).ConfigureAwait(false);
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
            return (await RegistrationsAsync(eventId, ct).ConfigureAwait(false)).First(x => x.Id == r.Id);
        }, ct).ConfigureAwait(false);
    }

    /// <summary>Invites a person (invite-only and referral events, or a personal invitation to any event).</summary>
    public async Task<RegistrationDto> InviteAsync(Guid eventId, InviteRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var e = await ManagedEventAsync(eventId, ct).ConfigureAwait(false);
        if (!await db.People.AnyAsync(p => p.Id == request.PersonId, ct).ConfigureAwait(false))
        {
            throw new NotFoundException("Person");
        }

        var now = access.Now;
        var r = await db.EventRegistrations.SingleOrDefaultAsync(x => x.EventId == eventId && x.PersonId == request.PersonId, ct).ConfigureAwait(false);
        if (r is { IsActive: true } or { Status: RegistrationStatus.Invited })
        {
            throw new DomainException("conflict", "This person is already invited or registered.");
        }

        if (r is null)
        {
            r = new EventRegistration(Guid.CreateVersion7(), e.Id, request.PersonId, RegistrationStatus.Invited, now, user.RequirePersonId());
            db.EventRegistrations.Add(r);
        }
        else
        {
            r.MoveTo(RegistrationStatus.Invited, now, user.RequirePersonId());
        }

        await audit.RecordAsync("event.invited", "Event", eventId, $"person={request.PersonId}", ct).ConfigureAwait(false);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return (await RegistrationsAsync(eventId, ct).ConfigureAwait(false)).First(x => x.Id == r.Id);
    }

    // ---------- helpers ----------

    private async Task StartRelationshipAsync(CommunityEvent e, Guid personId, string relationship, CancellationToken ct)
    {
        var type = Parse<RelationshipType>(relationship);
        var person = await db.People.SingleAsync(p => p.Id == personId, ct).ConfigureAwait(false);
        var branchId = e.BranchId ?? person.RegisteredBranchId
            ?? throw new DomainException("validation", "The event has no branch to attach the relationship to.");
        await access.RequireAsync(Permissions.PeopleUpdate, AccessScope.Branch(e.OrganizationId, branchId), ct).ConfigureAwait(false);
        if (await db.Memberships.AnyAsync(m => m.PersonId == personId && m.SubOrganizationId == null && m.Type == type && m.State != RelationshipState.Ended, ct)
            .ConfigureAwait(false))
        {
            return;
        }

        db.Memberships.Add(new OrganizationMembership(Guid.CreateVersion7(), personId, e.OrganizationId, null, type, branchId, access.Now));
        await audit.RecordAsync("relationship.started", "Person", personId, $"type={type} via=event:{e.Id}", ct).ConfigureAwait(false);
    }

    private async Task LeaveAsync(CommunityEvent e, EventRegistration r, RegistrationStatus newStatus, Guid? by, CancellationToken ct)
    {
        var hadSeat = r.Status == RegistrationStatus.Confirmed;
        r.MoveTo(newStatus, access.Now, by);
        if (hadSeat)
        {
            e.ReleaseSeat();
            await PromoteWaitlistAsync(e, ct).ConfigureAwait(false);
        }
    }

    /// <summary>Moves waitlisted registrations up, oldest first, while seats are free.</summary>
    private async Task PromoteWaitlistAsync(CommunityEvent e, CancellationToken ct)
    {
        if (!e.HasFreeSeat)
        {
            return;
        }

        var waiting = await db.EventRegistrations.Where(r => r.EventId == e.Id && r.Status == RegistrationStatus.Waitlisted)
            .OrderBy(r => r.UpdatedAtUtc).ToListAsync(ct).ConfigureAwait(false);
        foreach (var r in waiting)
        {
            if (!e.TryTakeSeat())
            {
                break;
            }

            r.MoveTo(RegistrationStatus.Confirmed, access.Now);
            await audit.RecordAsync("event.waitlist.promoted", "Event", e.Id, $"registration={r.Id}", ct).ConfigureAwait(false);
        }
    }

    private async Task<CommunityEvent> ManagedEventAsync(Guid eventId, CancellationToken ct)
    {
        var e = await db.Events.SingleOrDefaultAsync(x => x.Id == eventId, ct).ConfigureAwait(false) ?? throw new NotFoundException("Event");
        var profile = await access.ProfileAsync(ct).ConfigureAwait(false);
        if (!profile.Has(Permissions.EventManage, ScopeOf(e), access.Now))
        {
            if (!profile.HasAnywhere(Permissions.EventManage, access.Now))
            {
                throw new ForbiddenException(Permissions.EventManage);
            }

            throw new NotFoundException("Event");
        }

        return e;
    }

    private async Task<EventRegistration> RegistrationAsync(Guid eventId, Guid registrationId, CancellationToken ct) =>
        await db.EventRegistrations.SingleOrDefaultAsync(r => r.Id == registrationId && r.EventId == eventId, ct).ConfigureAwait(false)
            ?? throw new NotFoundException("Registration");

    private async Task ValidatePlacementAsync(Guid organizationId, SaveEventRequest request, CancellationToken ct)
    {
        if (request.BranchId is { } b && !await db.Branches.AnyAsync(x => x.Id == b && x.OrganizationId == organizationId, ct).ConfigureAwait(false))
        {
            throw new DomainException("validation", "Unknown branch.");
        }

        if (request.SubOrganizationId is { } s && !await db.SubOrganizations.AnyAsync(x => x.Id == s && x.OrganizationId == organizationId, ct).ConfigureAwait(false))
        {
            throw new DomainException("validation", "Unknown sub-organization.");
        }

        if (request.CourseId is { } c && !await db.Courses.AnyAsync(x => x.Id == c, ct).ConfigureAwait(false))
        {
            throw new DomainException("validation", "Unknown course.");
        }
    }

    private static string CheckType(string type) =>
        Types.Contains(type) ? type : throw new DomainException("validation", "Unknown event type.");

    private static T Parse<T>(string value) where T : struct, Enum =>
        Enum.TryParse<T>(value, ignoreCase: false, out var parsed) && Enum.IsDefined(parsed)
            ? parsed
            : throw new DomainException("validation", $"Unknown {typeof(T).Name} '{value}'.");

    private async Task<T> WithConcurrencyRetryAsync<T>(Func<Task<T>> action, CancellationToken ct)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await action().ConfigureAwait(false);
            }
            catch (DbUpdateConcurrencyException) when (attempt < 3)
            {
                foreach (var entry in db.ChangeTracker.Entries().ToList())
                {
                    entry.State = EntityState.Detached;
                }

                ct.ThrowIfCancellationRequested();
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new DomainException("conflict", "The event changed at the same time. Please try again.");
            }
        }
    }

    private sealed record Viewer(Guid? PersonId, bool HasRelationship, bool IsMember, IReadOnlyDictionary<Guid, RegistrationStatus> Registrations, AccessProfile? Profile, DateTimeOffset Now)
    {
        public bool Manages(CommunityEvent e) => Profile?.Has(Permissions.EventManage, ScopeOf(e), Now) ?? false;

        public bool CanSee(CommunityEvent e) => Manages(e) || e.Visibility switch
        {
            EventVisibility.Public => true,
            EventVisibility.Private => HasRelationship || Registrations.ContainsKey(e.Id),
            EventVisibility.Referral => Registrations.ContainsKey(e.Id),
            _ => false,
        };
    }

    private async Task<Viewer> ViewerAsync(CancellationToken ct)
    {
        if (user.PersonId is not { } personId)
        {
            return new Viewer(null, false, false, new Dictionary<Guid, RegistrationStatus>(), null, access.Now);
        }

        var relationships = await db.Memberships.AsNoTracking().Where(m => m.PersonId == personId && m.State == RelationshipState.Active)
            .Select(m => m.Type).ToListAsync(ct).ConfigureAwait(false);
        var registrations = await db.EventRegistrations.AsNoTracking().Where(r => r.PersonId == personId)
            .ToDictionaryAsync(r => r.EventId, r => r.Status, ct).ConfigureAwait(false);
        var profile = await access.ProfileAsync(ct).ConfigureAwait(false);
        return new Viewer(personId, relationships.Count > 0, relationships.Contains(RelationshipType.Member), registrations, profile, access.Now);
    }

    private async Task<IReadOnlyList<EventDto>> ToDtosAsync(IReadOnlyList<CommunityEvent> events, IReadOnlyDictionary<Guid, RegistrationStatus> mine, CancellationToken ct)
    {
        var branchIds = events.Where(e => e.BranchId != null).Select(e => e.BranchId!.Value).Distinct().ToList();
        var subIds = events.Where(e => e.SubOrganizationId != null).Select(e => e.SubOrganizationId!.Value).Distinct().ToList();
        var courseIds = events.Where(e => e.CourseId != null).Select(e => e.CourseId!.Value).Distinct().ToList();
        var branches = await db.Branches.AsNoTracking().Where(b => branchIds.Contains(b.Id)).ToDictionaryAsync(b => b.Id, b => b.Name, ct).ConfigureAwait(false);
        var subs = await db.SubOrganizations.AsNoTracking().Where(s => subIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s.Name, ct).ConfigureAwait(false);
        var courses = await db.Courses.AsNoTracking().Where(c => courseIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.Title, ct).ConfigureAwait(false);

        return events.Select(e => new EventDto(
            e.Id, e.Type, e.Title, e.Description, e.Location, e.StartsAtUtc, e.EndsAtUtc, e.Visibility.ToString(), e.RegistrationMode.ToString(),
            e.Capacity, e.ConfirmedCount, e.Capacity is { } cap ? Math.Max(0, cap - e.ConfirmedCount) : null, e.Status.ToString(),
            e.BranchId, e.BranchId is { } b ? branches.GetValueOrDefault(b) : null,
            e.SubOrganizationId, e.SubOrganizationId is { } s ? subs.GetValueOrDefault(s) : null,
            e.CourseId, e.CourseId is { } c ? courses.GetValueOrDefault(c) : null,
            mine.TryGetValue(e.Id, out var status) ? status.ToString() : null)).ToList();
    }
}
