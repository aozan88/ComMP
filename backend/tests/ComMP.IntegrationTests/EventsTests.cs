using System.Net;
using System.Net.Http.Json;
using ComMP.Application.Courses;
using ComMP.Application.Events;
using ComMP.Application.IdentityAccess;
using Microsoft.EntityFrameworkCore;

namespace ComMP.IntegrationTests;

/// <summary>
/// Slice D gate (ROADMAP Milestone 3): visibility, registration modes, capacity and waitlist, guest
/// requests with approval, scoped event management, courses and enrolments. Allowed and denied cases.
/// </summary>
public sealed class EventsTests(AfApi api) : IClassFixture<AfApi>
{
    private const string Ayse = "ayse@af.example.test";      // Member + GEA Volunteer
    private const string Zeynep = "zeynep@af.example.test";  // Member, Editor
    private const string Can = "can@af.example.test";        // Volunteer (not Member), Finance
    private const string Mehmet = "mehmet@af.example.test";  // BranchAdmin Eskişehir
    private const string Burak = "burak@af.example.test";    // Instructor + EventManager Eskişehir
    private const string Elif = "elif@af.example.test";      // OrgAdmin
    private const string Deniz = "deniz@af.example.test";    // Member, Owner
    private const string Sysadmin = "sysadmin@af.example.test"; // no relationship

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private Guid Eskisehir => api.SeedId("branch", "eskisehir");

    private Guid Gea => api.SeedId("suborg", "gea");

    private async Task<EventDto> CreateEventAsync(HttpClient staff, string visibility, string mode, int? capacity, Guid? branch = null, Guid? subOrg = null)
    {
        var response = await staff.PostAsJsonAsync("/api/manage/events", new SaveEventRequest(
            "seminar", $"Test {Guid.NewGuid():N}"[..13], null, null, DateTimeOffset.UtcNow.AddDays(3), null, visibility, mode, capacity,
            subOrg is null ? branch ?? Eskisehir : null, subOrg, null, true), Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var e = (await response.Content.ReadFromJsonAsync<EventDto>(Ct))!;
        api.TrackEvent(e.Id);
        return e;
    }

    private static async Task<string> StatusOfAsync(HttpClient client, Guid eventId) =>
        (await client.GetFromJsonAsync<List<MyRegistrationDto>>("/api/me/events", Ct))!.Single(r => r.Event.Id == eventId).Status;

    [Fact]
    public async Task Visibility_follows_relationship_and_invitation()
    {
        using var anonymous = api.Anonymous();
        using var ayse = await api.SignInAsync(Ayse);
        using var zeynep = await api.SignInAsync(Zeynep);
        using var sysadmin = await api.SignInAsync(Sysadmin);

        var guestView = (await anonymous.GetFromJsonAsync<List<EventDto>>("/api/events", Ct))!;
        Assert.All(guestView, e => Assert.Equal("Public", e.Visibility));
        Assert.Contains(guestView, e => e.Id == api.SeedId("event", "seminer"));

        var ayseView = (await ayse.GetFromJsonAsync<List<EventDto>>("/api/events", Ct))!;
        Assert.Contains(ayseView, e => e.Id == api.SeedId("event", "atolye"));
        Assert.Contains(ayseView, e => e.Id == api.SeedId("event", "aksam-yemegi") && e.MyRegistrationStatus == "Invited");

        var zeynepView = (await zeynep.GetFromJsonAsync<List<EventDto>>("/api/events", Ct))!;
        Assert.Contains(zeynepView, e => e.Id == api.SeedId("event", "atolye"));
        Assert.DoesNotContain(zeynepView, e => e.Id == api.SeedId("event", "aksam-yemegi"));
        Assert.Equal(HttpStatusCode.NotFound, (await zeynep.GetAsync($"/api/events/{api.SeedId("event", "aksam-yemegi")}", Ct)).StatusCode);

        var sysView = (await sysadmin.GetFromJsonAsync<List<EventDto>>("/api/events", Ct))!;
        Assert.DoesNotContain(sysView, e => e.Visibility == "Private");
    }

    [Fact]
    public async Task Member_only_and_invite_only_rules_are_enforced()
    {
        using var mehmet = await api.SignInAsync(Mehmet);
        using var can = await api.SignInAsync(Can);
        using var zeynep = await api.SignInAsync(Zeynep);
        using var deniz = await api.SignInAsync(Deniz);

        var membersOnly = await CreateEventAsync(mehmet, "Private", "MemberOnly", null);
        Assert.Equal(HttpStatusCode.Forbidden, (await can.PostAsync($"/api/events/{membersOnly.Id}/registrations", null, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await zeynep.PostAsync($"/api/events/{membersOnly.Id}/registrations", null, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await zeynep.PostAsync($"/api/events/{membersOnly.Id}/registrations", null, Ct)).StatusCode);

        var inviteOnly = await CreateEventAsync(mehmet, "Referral", "InviteOnly", 10);
        Assert.Equal(HttpStatusCode.NotFound, (await zeynep.PostAsync($"/api/events/{inviteOnly.Id}/registrations", null, Ct)).StatusCode);
        var denizId = api.SeedId("person", "deniz");
        Assert.Equal(HttpStatusCode.OK, (await mehmet.PostAsJsonAsync($"/api/manage/events/{inviteOnly.Id}/invitations", new InviteRequest(denizId), Ct)).StatusCode);
        Assert.Equal("Invited", await StatusOfAsync(deniz, inviteOnly.Id));
        Assert.Equal(HttpStatusCode.OK, (await deniz.PostAsync($"/api/events/{inviteOnly.Id}/registrations", null, Ct)).StatusCode);
        Assert.Equal("Confirmed", await StatusOfAsync(deniz, inviteOnly.Id));
    }

    [Fact]
    public async Task Capacity_waitlists_and_a_cancellation_moves_the_waitlist_up()
    {
        using var mehmet = await api.SignInAsync(Mehmet);
        using var zeynep = await api.SignInAsync(Zeynep);
        using var deniz = await api.SignInAsync(Deniz);
        var e = await CreateEventAsync(mehmet, "Public", "Open", 1);

        await deniz.PostAsync($"/api/events/{e.Id}/registrations", null, Ct);
        await zeynep.PostAsync($"/api/events/{e.Id}/registrations", null, Ct);
        Assert.Equal("Confirmed", await StatusOfAsync(deniz, e.Id));
        Assert.Equal("Waitlisted", await StatusOfAsync(zeynep, e.Id));

        Assert.Equal(HttpStatusCode.NoContent, (await deniz.DeleteAsync($"/api/events/{e.Id}/registrations/me", Ct)).StatusCode);
        Assert.Equal("Confirmed", await StatusOfAsync(zeynep, e.Id));
        Assert.Equal("Cancelled", await StatusOfAsync(deniz, e.Id));
        var after = (await zeynep.GetFromJsonAsync<EventDto>($"/api/events/{e.Id}", Ct))!;
        Assert.Equal(1, after.ConfirmedCount);
        Assert.Equal(0, after.SeatsLeft);
    }

    [Fact]
    public async Task Two_people_cannot_take_the_last_seat_at_the_same_time()
    {
        using var mehmet = await api.SignInAsync(Mehmet);
        using var zeynep = await api.SignInAsync(Zeynep);
        using var deniz = await api.SignInAsync(Deniz);
        using var elif = await api.SignInAsync(Elif);
        var e = await CreateEventAsync(mehmet, "Public", "Open", 1);

        await Task.WhenAll(
            zeynep.PostAsync($"/api/events/{e.Id}/registrations", null, Ct),
            deniz.PostAsync($"/api/events/{e.Id}/registrations", null, Ct),
            elif.PostAsync($"/api/events/{e.Id}/registrations", null, Ct));

        var registrations = (await mehmet.GetFromJsonAsync<List<RegistrationDto>>($"/api/manage/events/{e.Id}/registrations", Ct))!;
        Assert.Single(registrations, r => r.Status == "Confirmed");
        Assert.Equal(2, registrations.Count(r => r.Status == "Waitlisted"));
        Assert.Equal(1, (await mehmet.GetFromJsonAsync<EventDto>($"/api/events/{e.Id}", Ct))!.ConfirmedCount);
    }

    [Fact]
    public async Task Guest_request_is_approved_and_converted_to_attendant_only_with_people_permission()
    {
        using var anonymous = api.Anonymous();
        using var mehmet = await api.SignInAsync(Mehmet);
        using var burak = await api.SignInAsync(Burak);
        var e = await CreateEventAsync(burak, "Public", "RequestApproval", 10);

        var request = new GuestEventRequest("Misafir", "Aday", $"guest.{Guid.NewGuid():N}@af.example.test", null, true);
        Assert.Equal(HttpStatusCode.Accepted, (await anonymous.PostAsJsonAsync($"/api/events/{e.Id}/guest-requests", request, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await anonymous.PostAsJsonAsync($"/api/events/{e.Id}/guest-requests", request with { PrivacyNoticeAcknowledged = false }, Ct)).StatusCode);

        var registration = Assert.Single((await burak.GetFromJsonAsync<List<RegistrationDto>>($"/api/manage/events/{e.Id}/registrations", Ct))!);
        Assert.Equal("Requested", registration.Status);
        Assert.Empty(registration.Relationships);

        // An event manager without People.Update may confirm, but not start a relationship.
        Assert.Equal(HttpStatusCode.Forbidden, (await burak.PostAsJsonAsync(
            $"/api/manage/events/{e.Id}/registrations/{registration.Id}/approve", new ApproveRegistrationRequest("Attendant"), Ct)).StatusCode);
        var approved = await mehmet.PostAsJsonAsync(
            $"/api/manage/events/{e.Id}/registrations/{registration.Id}/approve", new ApproveRegistrationRequest("Attendant"), Ct);
        Assert.Equal(HttpStatusCode.OK, approved.StatusCode);
        var dto = (await approved.Content.ReadFromJsonAsync<RegistrationDto>(Ct))!;
        Assert.Equal("Confirmed", dto.Status);
        Assert.Equal(["Attendant"], dto.Relationships);
    }

    [Fact]
    public async Task Event_management_is_scoped()
    {
        using var ayse = await api.SignInAsync(Ayse);
        using var burak = await api.SignInAsync(Burak);
        using var elif = await api.SignInAsync(Elif);
        var geaEvent = await CreateEventAsync(elif, "Private", "Open", null, subOrg: Gea);

        Assert.Equal(HttpStatusCode.Forbidden, (await ayse.GetAsync("/api/manage/events", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await ayse.PostAsJsonAsync("/api/manage/events", new SaveEventRequest(
            "seminar", "Yetkisiz", null, null, DateTimeOffset.UtcNow.AddDays(1), null, "Public", "Open", null, Eskisehir, null, null, true), Ct)).StatusCode);

        var burakList = (await burak.GetFromJsonAsync<List<EventDto>>("/api/manage/events", Ct))!;
        Assert.DoesNotContain(burakList, e => e.Id == geaEvent.Id);
        Assert.Contains(burakList, e => e.Id == api.SeedId("event", "seminer"));
        Assert.Equal(HttpStatusCode.NotFound, (await burak.GetAsync($"/api/manage/events/{geaEvent.Id}/registrations", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await burak.PostAsJsonAsync("/api/manage/events", new SaveEventRequest(
            "seminar", "GEA", null, null, DateTimeOffset.UtcNow.AddDays(1), null, "Public", "Open", null, null, Gea, null, true), Ct)).StatusCode);
        Assert.Contains((await elif.GetFromJsonAsync<List<EventDto>>("/api/manage/events", Ct))!, e => e.Id == geaEvent.Id);
    }

    [Fact]
    public async Task Enrolment_is_course_participation_and_grants_nothing()
    {
        using var mehmet = await api.SignInAsync(Mehmet);
        using var burak = await api.SignInAsync(Burak);
        using var zeynep = await api.SignInAsync(Zeynep);
        var created = await mehmet.PostAsJsonAsync("/api/manage/courses", new SaveCourseRequest(
            "Test Kursu", null, "Cmt 10:00", DateOnly.FromDateTime(DateTime.UtcNow), null, 1, Eskisehir, null, api.SeedId("person", "burak")), Ct);
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        var course = (await created.Content.ReadFromJsonAsync<CourseDto>(Ct))!;
        api.TrackCourse(course.Id);

        var before = (await zeynep.GetFromJsonAsync<MeDto>("/api/me", Ct))!;
        var zeynepId = api.SeedId("person", "zeynep");
        Assert.Equal(HttpStatusCode.Forbidden, (await burak.PostAsJsonAsync($"/api/manage/courses/{course.Id}/enrolments", new EnrolRequest(zeynepId), Ct)).StatusCode);
        var enrolled = await mehmet.PostAsJsonAsync($"/api/manage/courses/{course.Id}/enrolments", new EnrolRequest(zeynepId), Ct);
        Assert.Equal(HttpStatusCode.OK, enrolled.StatusCode);
        var enrolment = (await enrolled.Content.ReadFromJsonAsync<EnrolmentDto>(Ct))!;
        Assert.Equal(HttpStatusCode.Conflict, (await mehmet.PostAsJsonAsync($"/api/manage/courses/{course.Id}/enrolments",
            new EnrolRequest(api.SeedId("person", "ayse")), Ct)).StatusCode); // capacity 1

        // The instructor sees the roster and can update an enrolment; other members cannot.
        Assert.Single((await burak.GetFromJsonAsync<List<EnrolmentDto>>($"/api/manage/courses/{course.Id}/enrolments", Ct))!);
        Assert.Equal(HttpStatusCode.Forbidden, (await zeynep.GetAsync($"/api/manage/courses/{course.Id}/enrolments", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await burak.PutAsJsonAsync($"/api/manage/courses/{course.Id}/enrolments/{enrolment.Id}",
            new ChangeEnrolmentRequest("Paused"), Ct)).StatusCode);

        var after = (await zeynep.GetFromJsonAsync<MeDto>("/api/me", Ct))!;
        Assert.Equal(before.Relationships.Count, after.Relationships.Count);
        Assert.Equal(before.PermissionsInActiveBranch, after.PermissionsInActiveBranch);
        Assert.Contains((await zeynep.GetFromJsonAsync<List<MyEnrolmentDto>>("/api/me/courses", Ct))!, x => x.Course.Id == course.Id && x.Status == "Paused");
    }
}

/// <summary>Budox: same rules, its own courses and events (O-1).</summary>
public sealed class BudoxEventsTests(BudoxApi api) : IClassFixture<BudoxApi>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Guests_see_fight_night_and_courses_but_only_the_invited_member_sees_the_camp()
    {
        using var anonymous = api.Anonymous();
        using var mert = await api.SignInAsync("mert@budox.example.test");
        using var paul = await api.SignInAsync("paul@budox.example.test");

        var guest = (await anonymous.GetFromJsonAsync<List<EventDto>>("/api/events", Ct))!;
        Assert.Contains(guest, e => e.Id == api.SeedId("event", "fight-night"));
        Assert.DoesNotContain(guest, e => e.Id == api.SeedId("event", "camp"));
        Assert.Contains((await mert.GetFromJsonAsync<List<EventDto>>("/api/events", Ct))!, e => e.Id == api.SeedId("event", "camp") && e.MyRegistrationStatus == "Invited");
        Assert.DoesNotContain((await paul.GetFromJsonAsync<List<EventDto>>("/api/events", Ct))!, e => e.Id == api.SeedId("event", "camp"));

        var courses = (await anonymous.GetFromJsonAsync<List<CourseDto>>("/api/courses", Ct))!;
        Assert.Equal(4, courses.Count);
        Assert.Contains((await mert.GetFromJsonAsync<List<MyEnrolmentDto>>("/api/me/courses", Ct))!, x => x.Course.Title == "Boxen");
    }
}
