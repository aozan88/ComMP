using ComMP.Application.Audit;
using ComMP.Application.Common;
using ComMP.Application.IdentityAccess;
using ComMP.Application.Organization;
using ComMP.Application.Platform;
using ComMP.Domain.Common;
using ComMP.Domain.IdentityAccess;
using ComMP.Domain.People;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

// EF translates string.ToLower() to SQL lower(); culture overloads are not translatable.
#pragma warning disable CA1304, CA1311

namespace ComMP.Application.People;

public sealed record PersonListItemDto(
    Guid Id,
    string DisplayName,
    IReadOnlyList<string> Relationships,
    string? Engagement,
    DateOnly? NextFollowUpOn,
    DateTimeOffset? LastFollowUpAtUtc,
    string? ResponsibleName);

public sealed record ContactDto(string Kind, string Value, bool IsPrimary);

public sealed record ConsentDto(Guid Id, string Purpose, string Version, DateTimeOffset GivenAtUtc, DateTimeOffset? WithdrawnAtUtc);

public sealed record PrivacyDto(string CurrentNoticeVersion, DateTimeOffset? AcknowledgedAtUtc, string? AcknowledgedVersion, IReadOnlyList<ConsentDto> Consents);

/// <summary>What the caller may do on this card; the UI only hides, the server enforces.</summary>
public sealed record PersonCapabilitiesDto(bool CanUpdate, bool CanWriteFollowUp, bool CanReadRestrictedNotes, bool CanReadPaymentSummary);

/// <summary>Read-only payment status derived from Finance (D-07), per purpose and currency.</summary>
public sealed record PaymentSummaryDto(IReadOnlyList<ComMP.Application.Finance.PaymentSummaryLine> Lines);

public sealed record PersonCardDto(
    Guid Id,
    string GivenName,
    string FamilyName,
    string DisplayName,
    string PreferredLanguage,
    IReadOnlyList<ContactDto> Contacts,
    IReadOnlyList<RelationshipDto> Relationships,
    Guid? RegisteredBranchId,
    string? RegisteredBranchName,
    string? Source,
    DateOnly? FirstContactOn,
    Guid? ResponsiblePersonId,
    string? ResponsibleName,
    DateOnly? NextFollowUpOn,
    string? Engagement,
    string? ParticipationTendency,
    string? DevelopmentStage,
    DateTimeOffset? LastFollowUpAtUtc,
    PrivacyDto Privacy,
    PersonCapabilitiesDto Capabilities,
    PaymentSummaryDto? PaymentSummary);

public sealed record CreatePersonRequest(
    string GivenName,
    string FamilyName,
    string? PreferredLanguage,
    string? Email,
    string? Phone,
    Guid? BranchId,
    string? Source,
    DateOnly? FirstContactOn,
    bool PrivacyNoticeAcknowledged);

public sealed record UpdateTrackingRequest(string? Source, DateOnly? FirstContactOn, Guid? ResponsiblePersonId, DateOnly? NextFollowUpOn);

public sealed record FollowUpSelectionsRequest(
    DateOnly ContactedOn,
    string? Engagement,
    string? ParticipationTendency,
    string? DevelopmentStage,
    string? Action,
    IReadOnlyList<string>? Observations,
    DateOnly? NextFollowUpOn);

public sealed record RecordFollowUpRequest(
    DateOnly ContactedOn,
    string? Engagement,
    string? ParticipationTendency,
    string? DevelopmentStage,
    string? Action,
    IReadOnlyList<string>? Observations,
    DateOnly? NextFollowUpOn,
    string Summary,
    string? PrivateNote);

/// <summary>Source is "template" (deterministic) or "assistant" (rephrased by the configured provider).</summary>
public sealed record NotePreviewDto(string Summary, string Language, string Source);

public sealed record FollowUpDto(
    Guid Id,
    DateTimeOffset RecordedAtUtc,
    DateOnly ContactedOn,
    Guid AuthorPersonId,
    string AuthorName,
    string? Engagement,
    string? ParticipationTendency,
    string? DevelopmentStage,
    string? Action,
    IReadOnlyList<string> Observations,
    DateOnly? NextFollowUpOn,
    string Summary,
    bool HasPrivateNote);

public sealed record PrivateNoteDto(Guid FollowUpId, string? PrivateNote);

public sealed record FollowUpChoiceDto(string Key, string Label);

public sealed record FollowUpOptionsDto(
    string Language,
    IReadOnlyList<FollowUpChoiceDto> Engagement,
    IReadOnlyList<FollowUpChoiceDto> ParticipationTendency,
    IReadOnlyList<FollowUpChoiceDto> DevelopmentStage,
    IReadOnlyList<FollowUpChoiceDto> Action,
    IReadOnlyList<FollowUpChoiceDto> Observations,
    IReadOnlyList<FollowUpChoiceDto> ConsentPurposes,
    string PrivacyNoticeVersion);

public sealed record RecordConsentRequest(string Purpose);

/// <summary>
/// People and follow-up use cases (Milestone 2: PEOPLE-01…07, D-24). Every read and write is
/// scoped (D-13); restricted notes are returned only by a separate, audited call (PEOPLE-07).
/// </summary>
public sealed class PeopleService(
    IAppDbContext db,
    ICurrentUser user,
    AccessService access,
    PeopleAccess people,
    OrganizationContext org,
    MeService me,
    AuditLog audit,
    IOptions<FollowUpOptions> options,
    IOptions<ProductOptions> product,
    INoteRewriter rewriter,
    IServiceProvider services)
{
    private FollowUpOptions Options => options.Value;

    public async Task<IReadOnlyList<PersonListItemDto>> ListAsync(string? search, string? engagement, bool dueOnly, int? take, CancellationToken ct)
    {
        var grant = await people.GrantAsync(Permissions.PeopleRead, ct).ConfigureAwait(false);
        if (grant.IsEmpty)
        {
            throw new ForbiddenException(Permissions.PeopleRead);
        }

        var query = people.Visible(grant).AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = $"%{search.Trim().ToLowerInvariant()}%";
            query = query.Where(p => EF.Functions.Like((p.GivenName + " " + p.FamilyName).ToLower(), term)
                || db.ContactPoints.Any(c => c.PersonId == p.Id && EF.Functions.Like(c.Value, term)));
        }

        if (!string.IsNullOrWhiteSpace(engagement))
        {
            query = query.Where(p => p.Engagement == engagement);
        }

        if (dueOnly)
        {
            var today = DateOnly.FromDateTime(access.Now.UtcDateTime);
            query = query.Where(p => p.NextFollowUpOn != null && p.NextFollowUpOn <= today);
        }

        var rows = await query.OrderBy(p => p.GivenName).ThenBy(p => p.FamilyName).Take(Math.Clamp(take ?? 100, 1, 500))
            .Select(p => new
            {
                p.Id,
                Name = p.GivenName + " " + p.FamilyName,
                p.Engagement,
                p.NextFollowUpOn,
                p.LastFollowUpAtUtc,
                Responsible = db.People.Where(r => r.Id == p.ResponsiblePersonId).Select(r => r.GivenName + " " + r.FamilyName).FirstOrDefault(),
                Relationships = db.Memberships.Where(m => m.PersonId == p.Id && m.State != RelationshipState.Ended)
                    .Select(m => new { m.Type, SubOrg = db.SubOrganizations.Where(s => s.Id == m.SubOrganizationId).Select(s => s.Name).FirstOrDefault() })
                    .ToList(),
            })
            .ToListAsync(ct).ConfigureAwait(false);

        return rows.Select(r => new PersonListItemDto(
            r.Id, r.Name,
            r.Relationships.Select(m => m.SubOrg is null ? m.Type.ToString() : $"{m.Type} ({m.SubOrg})").ToList(),
            r.Engagement, r.NextFollowUpOn, r.LastFollowUpAtUtc, r.Responsible)).ToList();
    }

    public async Task<PersonCardDto> CardAsync(Guid personId, CancellationToken ct)
    {
        await people.RequireAsync(Permissions.PeopleRead, personId, ct).ConfigureAwait(false);
        var person = await db.People.AsNoTracking().Include(p => p.Contacts).SingleAsync(p => p.Id == personId, ct).ConfigureAwait(false);

        var relationships = await me.RelationshipsOfAsync(personId, ct).ConfigureAwait(false);
        var registeredBranch = person.RegisteredBranchId is { } rb
            ? await db.Branches.Where(b => b.Id == rb).Select(b => b.Name).FirstOrDefaultAsync(ct).ConfigureAwait(false)
            : null;
        var responsible = person.ResponsiblePersonId is { } rp
            ? await db.People.Where(p => p.Id == rp).Select(p => p.GivenName + " " + p.FamilyName).FirstOrDefaultAsync(ct).ConfigureAwait(false)
            : null;

        var capabilities = new PersonCapabilitiesDto(
            await people.CanAsync(Permissions.PeopleUpdate, personId, ct).ConfigureAwait(false),
            await people.CanAsync(Permissions.PeopleFollowUpWrite, personId, ct).ConfigureAwait(false),
            await people.CanAsync(Permissions.PeopleRestrictedNotesRead, personId, ct).ConfigureAwait(false),
            await people.CanAsync(Permissions.PeoplePaymentSummaryRead, personId, ct).ConfigureAwait(false));

        return new PersonCardDto(
            person.Id, person.GivenName, person.FamilyName, person.DisplayName, person.PreferredLanguage,
            person.Contacts.OrderByDescending(c => c.IsPrimary).Select(c => new ContactDto(c.Kind.ToString(), c.Value, c.IsPrimary)).ToList(),
            relationships, person.RegisteredBranchId, registeredBranch,
            person.Source, person.FirstContactOn, person.ResponsiblePersonId, responsible, person.NextFollowUpOn,
            person.Engagement, person.ParticipationTendency, person.DevelopmentStage, person.LastFollowUpAtUtc,
            await PrivacyAsync(personId, ct).ConfigureAwait(false),
            capabilities,
            // D-07: payment state is a separate, permissioned summary derived from obligations.
            capabilities.CanReadPaymentSummary
                ? new PaymentSummaryDto(await services.GetRequiredService<ComMP.Application.Finance.FinanceService>()
                    .SummaryForPersonAsync(personId, ct).ConfigureAwait(false))
                : null);
    }

    /// <summary>Registers a person (lead) at a branch where the caller holds People.Update (PEOPLE-01).</summary>
    public async Task<PersonCardDto> CreateAsync(CreatePersonRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var organizationId = await org.OrganizationIdAsync(ct).ConfigureAwait(false);
        var branchId = request.BranchId ?? await ActiveBranchAsync(ct).ConfigureAwait(false)
            ?? throw new DomainException("validation", "Choose the branch that registers the person.");
        if (!await db.Branches.AnyAsync(b => b.Id == branchId && b.OrganizationId == organizationId, ct).ConfigureAwait(false))
        {
            throw new DomainException("validation", "Unknown branch.");
        }

        await access.RequireAsync(Permissions.PeopleUpdate, AccessScope.Branch(organizationId, branchId), ct).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(request.Email) && string.IsNullOrWhiteSpace(request.Phone))
        {
            throw new DomainException("validation", "Give an e-mail address or a phone number.");
        }

        var now = access.Now;
        var language = string.IsNullOrWhiteSpace(request.PreferredLanguage) ? DefaultLanguage() : request.PreferredLanguage.Trim();
        var person = new Person(Guid.CreateVersion7(), request.GivenName, request.FamilyName, language, now);
        person.RegisterAt(branchId);
        if (!string.IsNullOrWhiteSpace(request.Email))
        {
            person.AddContact(ContactKind.Email, request.Email, isPrimary: true);
        }

        if (!string.IsNullOrWhiteSpace(request.Phone))
        {
            person.AddContact(ContactKind.Phone, request.Phone, isPrimary: string.IsNullOrWhiteSpace(request.Email));
        }

        var actor = user.RequirePersonId();
        person.UpdateTracking(request.Source, request.FirstContactOn ?? DateOnly.FromDateTime(now.UtcDateTime), actor, null);
        db.People.Add(person);
        if (request.PrivacyNoticeAcknowledged)
        {
            db.PrivacyNoticeAcknowledgements.Add(new PrivacyNoticeAcknowledgement(person.Id, Options.PrivacyNoticeVersion, language, now, actor));
        }

        await audit.RecordAsync("person.created", "Person", person.Id, $"branch={branchId}", ct).ConfigureAwait(false);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return await CardAsync(person.Id, ct).ConfigureAwait(false);
    }

    public async Task<PersonCardDto> UpdateTrackingAsync(Guid personId, UpdateTrackingRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        await people.RequireAsync(Permissions.PeopleUpdate, personId, ct).ConfigureAwait(false);
        if (request.ResponsiblePersonId is { } responsible
            && !await db.UserAccounts.AnyAsync(a => a.PersonId == responsible, ct).ConfigureAwait(false))
        {
            throw new DomainException("validation", "The responsible person must have a staff account.");
        }

        var person = await db.People.SingleAsync(p => p.Id == personId, ct).ConfigureAwait(false);
        person.UpdateTracking(request.Source, request.FirstContactOn, request.ResponsiblePersonId, request.NextFollowUpOn);
        await audit.RecordAsync("person.tracking.updated", "Person", personId, null, ct).ConfigureAwait(false);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return await CardAsync(personId, ct).ConfigureAwait(false);
    }

    public FollowUpOptionsDto GetOptions(string? language)
    {
        var lang = string.IsNullOrWhiteSpace(language) ? DefaultLanguage() : language;
        IReadOnlyList<FollowUpChoiceDto> Map(List<FollowUpChoice> list) => list.Select(c => new FollowUpChoiceDto(c.Key, c.Label(lang))).ToList();
        var o = Options;
        return new FollowUpOptionsDto(lang, Map(o.Engagement), Map(o.ParticipationTendency), Map(o.DevelopmentStage), Map(o.Action),
            Map(o.Observations), Map(o.ConsentPurposes), o.PrivacyNoticeVersion);
    }

    /// <summary>Suggests a note from the selections only (PEOPLE-04). Nothing is saved.</summary>
    public async Task<NotePreviewDto> PreviewAsync(Guid personId, FollowUpSelectionsRequest request, string? language, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        await people.RequireAsync(Permissions.PeopleFollowUpWrite, personId, ct).ConfigureAwait(false);
        var selections = Validate(request.ContactedOn, request.Engagement, request.ParticipationTendency, request.DevelopmentStage,
            request.Action, request.Observations, request.NextFollowUpOn);
        var lang = string.IsNullOrWhiteSpace(language) ? DefaultLanguage() : language;
        var draft = NoteComposer.Compose(selections, Options, lang);
        var rewritten = await rewriter.RewriteAsync(selections, draft, lang, ct).ConfigureAwait(false);
        return string.IsNullOrWhiteSpace(rewritten)
            ? new NotePreviewDto(draft, lang, "template")
            : new NotePreviewDto(rewritten.Trim(), lang, "assistant");
    }

    /// <summary>Saves a follow-up after the staff member confirmed or edited the suggested note (PEOPLE-03/04).</summary>
    public async Task<FollowUpDto> RecordFollowUpAsync(Guid personId, RecordFollowUpRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        await people.RequireAsync(Permissions.PeopleFollowUpWrite, personId, ct).ConfigureAwait(false);
        var s = Validate(request.ContactedOn, request.Engagement, request.ParticipationTendency, request.DevelopmentStage,
            request.Action, request.Observations, request.NextFollowUpOn);

        var actor = user.RequirePersonId();
        var followUp = new FollowUp(Guid.CreateVersion7(), personId, actor, await ActiveBranchAsync(ct).ConfigureAwait(false), access.Now, s.ContactedOn,
            s.Engagement, s.ParticipationTendency, s.DevelopmentStage, s.Action, s.Observations, s.NextFollowUpOn,
            request.Summary, string.IsNullOrWhiteSpace(request.PrivateNote) ? null : request.PrivateNote.Trim());
        var person = await db.People.SingleAsync(p => p.Id == personId, ct).ConfigureAwait(false);
        person.ApplyFollowUp(followUp);
        db.FollowUps.Add(followUp);
        // Never log note contents: the audit entry names the record only.
        await audit.RecordAsync("followup.recorded", "Person", personId, $"followup={followUp.Id}", ct).ConfigureAwait(false);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return (await FollowUpsAsync(personId, ct).ConfigureAwait(false)).First(f => f.Id == followUp.Id);
    }

    public async Task<IReadOnlyList<FollowUpDto>> FollowUpsAsync(Guid personId, CancellationToken ct)
    {
        await people.RequireAsync(Permissions.PeopleRead, personId, ct).ConfigureAwait(false);
        var rows = await db.FollowUps.AsNoTracking().Where(f => f.PersonId == personId)
            .OrderByDescending(f => f.RecordedAtUtc).Take(100)
            .Select(f => new
            {
                FollowUp = f,
                Author = db.People.Where(a => a.Id == f.AuthorPersonId).Select(a => a.GivenName + " " + a.FamilyName).FirstOrDefault(),
            })
            .ToListAsync(ct).ConfigureAwait(false);
        return rows.Select(r => new FollowUpDto(
            r.FollowUp.Id, r.FollowUp.RecordedAtUtc, r.FollowUp.ContactedOn, r.FollowUp.AuthorPersonId, r.Author ?? string.Empty,
            r.FollowUp.Engagement, r.FollowUp.ParticipationTendency, r.FollowUp.DevelopmentStage, r.FollowUp.Action,
            r.FollowUp.Observations, r.FollowUp.NextFollowUpOn, r.FollowUp.Summary, r.FollowUp.HasPrivateNote)).ToList();
    }

    /// <summary>Reads one restricted note (PEOPLE-07). Every read is audited.</summary>
    public async Task<PrivateNoteDto> PrivateNoteAsync(Guid personId, Guid followUpId, CancellationToken ct)
    {
        await people.RequireAsync(Permissions.PeopleRestrictedNotesRead, personId, ct).ConfigureAwait(false);
        var note = await db.FollowUps.AsNoTracking().Where(f => f.Id == followUpId && f.PersonId == personId)
            .Select(f => new { f.PrivateNote }).SingleOrDefaultAsync(ct).ConfigureAwait(false)
            ?? throw new NotFoundException("Follow-up");
        await audit.RecordAsync("note.restricted.viewed", "FollowUp", followUpId, $"person={personId}", ct).ConfigureAwait(false);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return new PrivateNoteDto(followUpId, note.PrivateNote);
    }

    public async Task<PrivacyDto> AcknowledgePrivacyNoticeAsync(Guid personId, CancellationToken ct)
    {
        await people.RequireAsync(Permissions.PeopleUpdate, personId, ct).ConfigureAwait(false);
        var language = await db.People.Where(p => p.Id == personId).Select(p => p.PreferredLanguage).SingleAsync(ct).ConfigureAwait(false);
        db.PrivacyNoticeAcknowledgements.Add(new PrivacyNoticeAcknowledgement(personId, Options.PrivacyNoticeVersion, language, access.Now, user.RequirePersonId()));
        await audit.RecordAsync("privacy.notice.acknowledged", "Person", personId, $"version={Options.PrivacyNoticeVersion}", ct).ConfigureAwait(false);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return await PrivacyAsync(personId, ct).ConfigureAwait(false);
    }

    public async Task<PrivacyDto> RecordConsentAsync(Guid personId, RecordConsentRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        await people.RequireAsync(Permissions.PeopleUpdate, personId, ct).ConfigureAwait(false);
        if (Options.ConsentPurposes.TrueForAll(p => p.Key != request.Purpose))
        {
            throw new DomainException("validation", "Unknown consent purpose.");
        }

        if (await db.ConsentRecords.AnyAsync(c => c.PersonId == personId && c.Purpose == request.Purpose && c.WithdrawnAtUtc == null, ct).ConfigureAwait(false))
        {
            throw new DomainException("conflict", "This consent is already recorded.");
        }

        var language = await db.People.Where(p => p.Id == personId).Select(p => p.PreferredLanguage).SingleAsync(ct).ConfigureAwait(false);
        var consent = new ConsentRecord(personId, request.Purpose, Options.PrivacyNoticeVersion, language, access.Now, user.RequirePersonId());
        db.ConsentRecords.Add(consent);
        await audit.RecordAsync("consent.given", "Person", personId, $"purpose={request.Purpose}", ct).ConfigureAwait(false);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return await PrivacyAsync(personId, ct).ConfigureAwait(false);
    }

    public async Task<PrivacyDto> WithdrawConsentAsync(Guid personId, Guid consentId, CancellationToken ct)
    {
        await people.RequireAsync(Permissions.PeopleUpdate, personId, ct).ConfigureAwait(false);
        var consent = await db.ConsentRecords.SingleOrDefaultAsync(c => c.Id == consentId && c.PersonId == personId, ct).ConfigureAwait(false)
            ?? throw new NotFoundException("Consent");
        consent.Withdraw(access.Now);
        await audit.RecordAsync("consent.withdrawn", "Person", personId, $"purpose={consent.Purpose}", ct).ConfigureAwait(false);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return await PrivacyAsync(personId, ct).ConfigureAwait(false);
    }

    private async Task<PrivacyDto> PrivacyAsync(Guid personId, CancellationToken ct)
    {
        var ack = await db.PrivacyNoticeAcknowledgements.AsNoTracking().Where(a => a.PersonId == personId)
            .OrderByDescending(a => a.AcknowledgedAtUtc).FirstOrDefaultAsync(ct).ConfigureAwait(false);
        var consents = await db.ConsentRecords.AsNoTracking().Where(c => c.PersonId == personId).OrderBy(c => c.GivenAtUtc)
            .Select(c => new ConsentDto(c.Id, c.Purpose, c.Version, c.GivenAtUtc, c.WithdrawnAtUtc)).ToListAsync(ct).ConfigureAwait(false);
        return new PrivacyDto(Options.PrivacyNoticeVersion, ack?.AcknowledgedAtUtc, ack?.NoticeVersion, consents);
    }

    private FollowUpSelections Validate(
        DateOnly contactedOn, string? engagement, string? tendency, string? stage, string? action, IReadOnlyList<string>? observations, DateOnly? next)
    {
        var o = Options;
        static string? Check(List<FollowUpChoice> list, string? key, string field) =>
            string.IsNullOrWhiteSpace(key) ? null
            : list.Exists(c => c.Key == key) ? key
            : throw new DomainException("validation", $"Unknown {field} option.");

        var obs = (observations ?? []).Select(x => Check(o.Observations, x, "observation")!).Distinct(StringComparer.Ordinal).ToList();
        if (next is not null && next < contactedOn)
        {
            throw new DomainException("validation", "The next follow-up date cannot be before the contact date.");
        }

        return new FollowUpSelections(contactedOn, Check(o.Engagement, engagement, "engagement"),
            Check(o.ParticipationTendency, tendency, "participation tendency"), Check(o.DevelopmentStage, stage, "development stage"),
            Check(o.Action, action, "action"), obs, next);
    }

    private async Task<Guid?> ActiveBranchAsync(CancellationToken ct)
    {
        var accountId = user.UserAccountId;
        return accountId is null ? null
            : await db.UserAccounts.Where(a => a.Id == accountId).Select(a => a.ActiveBranchId).FirstOrDefaultAsync(ct).ConfigureAwait(false);
    }

    private string DefaultLanguage() => product.Value.DefaultCulture;
}
