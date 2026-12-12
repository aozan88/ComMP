using System.Net;
using System.Net.Http.Json;
using ComMP.Application.Audit;
using ComMP.Application.People;
using ComMP.Domain.Organization;
using ComMP.Domain.People;
using Microsoft.EntityFrameworkCore;

namespace ComMP.IntegrationTests;

/// <summary>
/// Slice C gate (ROADMAP Milestone 2): scoped people records, quick follow-up with a confirmed
/// note, restricted notes with audited reads, privacy records. Allowed and denied cases.
/// </summary>
public sealed class PeopleTests(AfApi api) : IClassFixture<AfApi>, IAsyncLifetime
{
    private const string Ayse = "ayse@af.example.test";      // Member, no roles
    private const string Mehmet = "mehmet@af.example.test";  // BranchAdmin Eskişehir
    private const string Elif = "elif@af.example.test";      // OrgAdmin
    private const string Burak = "burak@af.example.test";    // Instructor Eskişehir
    private const string Deniz = "deniz@af.example.test";    // Owner: People.Read, no restricted notes
    private const string Can = "can@af.example.test";        // Finance
    private const string Sysadmin = "sysadmin@af.example.test";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private Guid Org => api.SeedId("organization", "aktiffelsefe");

    private Guid Eskisehir => api.SeedId("branch", "eskisehir");

    private Guid OtherBranch => api.SeedId("branch", "test-other");

    private Guid Emre => api.SeedId("person", "emre");

    private Guid OtherLead => api.SeedId("person", "test-other-lead");

    public async ValueTask InitializeAsync() =>
        await api.WithDbAsync(async db =>
        {
            if (!await db.Branches.AnyAsync(b => b.Id == OtherBranch, Ct))
            {
                db.Branches.Add(new Branch(OtherBranch, Org, "Test Şubesi", "test-other", null));
            }

            if (!await db.People.AnyAsync(p => p.Id == OtherLead, Ct))
            {
                var lead = new Person(OtherLead, "Başka", "Şube", "tr", DateTimeOffset.UtcNow);
                lead.RegisterAt(OtherBranch);
                db.People.Add(lead);
            }
        });

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Relationship_alone_or_system_roles_give_no_access_to_people()
    {
        using var ayse = await api.SignInAsync(Ayse);
        using var sysadmin = await api.SignInAsync(Sysadmin);
        using var can = await api.SignInAsync(Can);

        Assert.Equal(HttpStatusCode.Forbidden, (await ayse.GetAsync("/api/people", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await sysadmin.GetAsync("/api/people", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await can.GetAsync($"/api/people/{Emre}", Ct)).StatusCode);
    }

    [Fact]
    public async Task Branch_admin_sees_own_branch_only_and_org_admin_sees_all()
    {
        using var mehmet = await api.SignInAsync(Mehmet);
        using var elif = await api.SignInAsync(Elif);

        var branchList = (await mehmet.GetFromJsonAsync<List<PersonListItemDto>>("/api/people", Ct))!;
        Assert.Contains(branchList, p => p.Id == Emre);
        Assert.Contains(branchList, p => p.Id == api.SeedId("person", "selin"));
        Assert.DoesNotContain(branchList, p => p.Id == OtherLead);
        Assert.Equal(HttpStatusCode.NotFound, (await mehmet.GetAsync($"/api/people/{OtherLead}", Ct)).StatusCode);

        var orgList = (await elif.GetFromJsonAsync<List<PersonListItemDto>>("/api/people", Ct))!;
        Assert.Contains(orgList, p => p.Id == OtherLead);
        Assert.Equal(HttpStatusCode.OK, (await elif.GetAsync($"/api/people/{OtherLead}", Ct)).StatusCode);

        var search = (await mehmet.GetFromJsonAsync<List<PersonListItemDto>>("/api/people?search=emre", Ct))!;
        Assert.Equal(Emre, Assert.Single(search).Id);
    }

    [Fact]
    public async Task Branch_admin_registers_a_person_in_own_branch_but_not_elsewhere()
    {
        using var mehmet = await api.SignInAsync(Mehmet);
        using var burak = await api.SignInAsync(Burak);

        var created = await mehmet.PostAsJsonAsync("/api/people", new CreatePersonRequest(
            "Yeni", "Aday", null, $"yeni.{Guid.NewGuid():N}@af.example.test", null, Eskisehir, "Seminer", null, true), Ct);
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        var card = (await created.Content.ReadFromJsonAsync<PersonCardDto>(Ct))!;
        api.Track(card.Id);
        Assert.Equal(Eskisehir, card.RegisteredBranchId);
        Assert.NotNull(card.Privacy.AcknowledgedAtUtc);
        Assert.Empty(card.Relationships); // a lead is a Guest: no relationship record (O-2)

        Assert.Equal(HttpStatusCode.Forbidden, (await mehmet.PostAsJsonAsync("/api/people", new CreatePersonRequest(
            "Başka", "Yer", null, "baska@af.example.test", null, OtherBranch, null, null, false), Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await burak.PostAsJsonAsync("/api/people", new CreatePersonRequest(
            "Eğitmen", "Ekledi", null, "egitmen@af.example.test", null, Eskisehir, null, null, false), Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await mehmet.PostAsJsonAsync("/api/people", new CreatePersonRequest(
            "İletişimsiz", "Kişi", null, null, null, Eskisehir, null, null, false), Ct)).StatusCode);
    }

    [Fact]
    public async Task Follow_up_note_is_suggested_from_selections_then_saved_and_private_note_stays_restricted()
    {
        using var burak = await api.SignInAsync(Burak);
        using var deniz = await api.SignInAsync(Deniz);
        var person = await NewLeadAsync();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var selections = new FollowUpSelectionsRequest(today, "exploring", "interested", null, "invite_event", ["asked_questions"], today.AddDays(7));

        var preview1 = await (await burak.PostAsJsonAsync($"/api/people/{person}/follow-ups/preview", selections, Ct)).Content.ReadFromJsonAsync<NotePreviewDto>(Ct);
        var preview2 = await (await burak.PostAsJsonAsync($"/api/people/{person}/follow-ups/preview", selections, Ct)).Content.ReadFromJsonAsync<NotePreviewDto>(Ct);
        Assert.Equal(preview1!.Summary, preview2!.Summary);
        Assert.Contains("Soru sordu", preview1.Summary, StringComparison.Ordinal);
        Assert.Contains("Etkinliğe davet et", preview1.Summary, StringComparison.Ordinal);

        var saved = await burak.PostAsJsonAsync($"/api/people/{person}/follow-ups", new RecordFollowUpRequest(
            today, "exploring", "interested", null, "invite_event", ["asked_questions"], today.AddDays(7),
            preview1.Summary + " Düzenlendi.", "Gizli not içeriği"), Ct);
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        var followUp = (await saved.Content.ReadFromJsonAsync<FollowUpDto>(Ct))!;
        Assert.True(followUp.HasPrivateNote);
        Assert.EndsWith("Düzenlendi.", followUp.Summary, StringComparison.Ordinal);

        // The card reflects the latest selections.
        var card = (await burak.GetFromJsonAsync<PersonCardDto>($"/api/people/{person}", Ct))!;
        Assert.Equal("exploring", card.Engagement);
        Assert.Equal(today.AddDays(7), card.NextFollowUpOn);

        // History never carries the private note.
        var history = await burak.GetStringAsync($"/api/people/{person}/follow-ups", Ct);
        Assert.DoesNotContain("Gizli not", history, StringComparison.Ordinal);

        // Owner can read the person but not restricted notes.
        var ownerCard = (await deniz.GetFromJsonAsync<PersonCardDto>($"/api/people/{person}", Ct))!;
        Assert.False(ownerCard.Capabilities.CanReadRestrictedNotes);
        Assert.NotNull(ownerCard.PaymentSummary); // Owner holds Finance.Read and People.PaymentSummary.Read (D-07)
        Assert.Equal(HttpStatusCode.Forbidden,
            (await deniz.GetAsync($"/api/people/{person}/follow-ups/{followUp.Id}/private-note", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await deniz.PostAsJsonAsync($"/api/people/{person}/follow-ups", new RecordFollowUpRequest(
            today, null, null, null, null, [], null, "Not", null), Ct)).StatusCode);

        // An instructor in the branch can, and the read is audited.
        var note = (await burak.GetFromJsonAsync<PrivateNoteDto>($"/api/people/{person}/follow-ups/{followUp.Id}/private-note", Ct))!;
        Assert.Equal("Gizli not içeriği", note.PrivateNote);
        using var elif = await api.SignInAsync(Elif);
        var audit = (await elif.GetFromJsonAsync<List<AuditEventDto>>("/api/admin/audit?take=50", Ct))!;
        Assert.Contains(audit, a => a.Action == "note.restricted.viewed" && a.EntityId == followUp.Id);
        Assert.DoesNotContain(audit, a => (a.Summary ?? string.Empty).Contains("Gizli", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Follow_up_rejects_options_the_organization_did_not_configure()
    {
        using var burak = await api.SignInAsync(Burak);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var response = await burak.PostAsJsonAsync($"/api/people/{Emre}/follow-ups", new RecordFollowUpRequest(
            today, "depressed", null, null, null, [], null, "Not", null), Ct);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var earlier = await burak.PostAsJsonAsync($"/api/people/{Emre}/follow-ups", new RecordFollowUpRequest(
            today, null, null, null, null, [], today.AddDays(-1), "Not", null), Ct);
        Assert.Equal(HttpStatusCode.BadRequest, earlier.StatusCode);
    }

    [Fact]
    public async Task Consent_is_recorded_per_purpose_and_withdrawal_keeps_history()
    {
        using var mehmet = await api.SignInAsync(Mehmet);
        using var burak = await api.SignInAsync(Burak);
        var person = await NewLeadAsync();

        var given = await mehmet.PostAsJsonAsync($"/api/people/{person}/consents", new RecordConsentRequest("media_publication"), Ct);
        var privacy = (await given.Content.ReadFromJsonAsync<PrivacyDto>(Ct))!;
        var consent = Assert.Single(privacy.Consents);
        Assert.Equal(HttpStatusCode.Conflict,
            (await mehmet.PostAsJsonAsync($"/api/people/{person}/consents", new RecordConsentRequest("media_publication"), Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await mehmet.PostAsJsonAsync($"/api/people/{person}/consents", new RecordConsentRequest("health_data"), Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await burak.PostAsJsonAsync($"/api/people/{person}/consents", new RecordConsentRequest("marketing_messages"), Ct)).StatusCode);

        var withdrawn = (await (await mehmet.DeleteAsync($"/api/people/{person}/consents/{consent.Id}", Ct)).Content.ReadFromJsonAsync<PrivacyDto>(Ct))!;
        Assert.NotNull(Assert.Single(withdrawn.Consents).WithdrawnAtUtc);
        var again = (await (await mehmet.PostAsJsonAsync($"/api/people/{person}/consents", new RecordConsentRequest("media_publication"), Ct))
            .Content.ReadFromJsonAsync<PrivacyDto>(Ct))!;
        Assert.Equal(2, again.Consents.Count);
    }

    [Fact]
    public async Task Follow_up_options_come_from_the_product_configuration()
    {
        using var burak = await api.SignInAsync(Burak);
        var options = (await burak.GetFromJsonAsync<FollowUpOptionsDto>("/api/people/follow-up-options", Ct))!;
        Assert.Equal("tr", options.Language);
        Assert.Contains(options.Engagement, c => c.Key == "reengage" && c.Label == "Yeniden iletişim gerekli");
        Assert.Contains(options.ConsentPurposes, c => c.Key == "media_publication");
    }

    private async Task<Guid> NewLeadAsync()
    {
        var person = new Person(Guid.CreateVersion7(), "Takip", "Kişi " + Guid.NewGuid().ToString("N")[..6], "tr", DateTimeOffset.UtcNow);
        person.RegisterAt(Eskisehir);
        api.Track(person.Id);
        await api.WithDbAsync(db =>
        {
            db.People.Add(person);
            return Task.CompletedTask;
        });
        return person.Id;
    }
}

/// <summary>Budox runs the same rules on its own data (O-1).</summary>
public sealed class BudoxPeopleTests(BudoxApi api) : IClassFixture<BudoxApi>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Instructor_reads_seeded_lead_and_private_note_but_finance_cannot()
    {
        using var lena = await api.SignInAsync("lena@budox.example.test");
        using var paul = await api.SignInAsync("paul@budox.example.test");
        var tobias = api.SeedId("person", "tobias");

        var card = (await lena.GetFromJsonAsync<PersonCardDto>($"/api/people/{tobias}", Ct))!;
        Assert.Equal("new", card.Engagement);
        var followUp = Assert.Single((await lena.GetFromJsonAsync<List<FollowUpDto>>($"/api/people/{tobias}/follow-ups", Ct))!);
        Assert.True(followUp.HasPrivateNote);
        var note = (await lena.GetFromJsonAsync<PrivateNoteDto>($"/api/people/{tobias}/follow-ups/{followUp.Id}/private-note", Ct))!;
        Assert.NotNull(note.PrivateNote);

        Assert.Equal(HttpStatusCode.Forbidden, (await paul.GetAsync($"/api/people/{tobias}", Ct)).StatusCode);
        var options = (await lena.GetFromJsonAsync<FollowUpOptionsDto>("/api/people/follow-up-options", Ct))!;
        Assert.Equal("de", options.Language);
    }
}
