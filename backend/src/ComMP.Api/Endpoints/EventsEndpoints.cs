using ComMP.Api.Auth;
using ComMP.Application.Courses;
using ComMP.Application.Events;

namespace ComMP.Api.Endpoints;

internal static class EventsEndpoints
{
    public static IEndpointRouteBuilder MapEventsEndpoints(this IEndpointRouteBuilder app)
    {
        // Viewer side: anonymous callers see public events; a signed-in caller also sees what their relationships and invitations allow.
        var events = app.MapGroup("/api/events").WithTags("Events");
        events.MapGet("/", async (bool? includePast, EventsService s, CancellationToken ct) =>
                TypedResults.Ok(await s.VisibleAsync(includePast ?? false, ct).ConfigureAwait(false)))
            .WithName("ListEvents").WithSummary("Published events the caller may see (EVT-02). Works without signing in (public events only).");
        events.MapGet("/{eventId:guid}", async (Guid eventId, EventsService s, CancellationToken ct) =>
                TypedResults.Ok(await s.GetAsync(eventId, ct).ConfigureAwait(false)))
            .WithName("GetEvent").ProducesProblem(StatusCodes.Status404NotFound);
        events.MapPost("/{eventId:guid}/registrations", async (Guid eventId, EventsService s, CancellationToken ct) =>
                TypedResults.Ok(await s.RegisterAsync(eventId, ct).ConfigureAwait(false)))
            .RequireAuthorization().WithName("RegisterForEvent")
            .WithSummary("Join, request to join, or accept an invitation. Open events confirm or waitlist by capacity.")
            .ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status409Conflict);
        events.MapDelete("/{eventId:guid}/registrations/me", async (Guid eventId, EventsService s, CancellationToken ct) =>
            {
                await s.CancelMineAsync(eventId, ct).ConfigureAwait(false);
                return TypedResults.NoContent();
            })
            .RequireAuthorization().WithName("CancelMyRegistration").WithSummary("Cancel my registration or decline an invitation; the waitlist moves up.")
            .ProducesProblem(StatusCodes.Status404NotFound);
        events.MapPost("/{eventId:guid}/guest-requests", async (Guid eventId, GuestEventRequest body, EventsService s, CancellationToken ct) =>
                TypedResults.Accepted((string?)null, await s.GuestRequestAsync(eventId, body, ct).ConfigureAwait(false)))
            .RequireRateLimiting(AuthenticationSetup.AuthRateLimit).WithName("RequestEventAsGuest")
            .WithSummary("A guest without an account asks to attend a public event. Staff approve it.")
            .ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status404NotFound);

        app.MapGet("/api/me/events", async (EventsService s, CancellationToken ct) => TypedResults.Ok(await s.MineAsync(ct).ConfigureAwait(false)))
            .RequireAuthorization().WithTags("Me").WithName("ListMyEvents").WithSummary("My registrations and invitations.");
        app.MapGet("/api/me/courses", async (CoursesService s, CancellationToken ct) => TypedResults.Ok(await s.MineAsync(ct).ConfigureAwait(false)))
            .RequireAuthorization().WithTags("Me").WithName("ListMyCourses").WithSummary("My course enrolments.");
        app.MapGet("/api/courses", async (CoursesService s, CancellationToken ct) => TypedResults.Ok(await s.OpenAsync(ct).ConfigureAwait(false)))
            .WithTags("Courses").WithName("ListOpenCourses").WithSummary("Open courses, for anyone.");

        // Staff side.
        var manage = app.MapGroup("/api/manage").RequireAuthorization()
            .ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status404NotFound);
        var me = manage.MapGroup("/events").WithTags("Event management");
        me.MapGet("/", async (EventsService s, CancellationToken ct) => TypedResults.Ok(await s.ManagedAsync(ct).ConfigureAwait(false)))
            .WithName("ListManagedEvents").WithSummary("Events in the caller's Event.Manage scopes, drafts included.");
        me.MapPost("/", async (SaveEventRequest body, EventsService s, CancellationToken ct) => TypedResults.Ok(await s.CreateAsync(body, ct).ConfigureAwait(false)))
            .WithName("CreateEvent").WithSummary("Create an event at a branch, sub-organization or the organization. Audited.")
            .ProducesProblem(StatusCodes.Status400BadRequest);
        me.MapPut("/{eventId:guid}", async (Guid eventId, SaveEventRequest body, EventsService s, CancellationToken ct) =>
                TypedResults.Ok(await s.UpdateAsync(eventId, body, ct).ConfigureAwait(false)))
            .WithName("UpdateEvent").ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status409Conflict);
        me.MapPost("/{eventId:guid}/cancel", async (Guid eventId, EventsService s, CancellationToken ct) =>
            {
                await s.CancelEventAsync(eventId, ct).ConfigureAwait(false);
                return TypedResults.NoContent();
            })
            .WithName("CancelEvent");
        me.MapGet("/{eventId:guid}/registrations", async (Guid eventId, EventsService s, CancellationToken ct) =>
                TypedResults.Ok(await s.RegistrationsAsync(eventId, ct).ConfigureAwait(false)))
            .WithName("ListEventRegistrations");
        me.MapPost("/{eventId:guid}/registrations/{registrationId:guid}/approve",
                async (Guid eventId, Guid registrationId, ApproveRegistrationRequest body, EventsService s, CancellationToken ct) =>
                    TypedResults.Ok(await s.ApproveAsync(eventId, registrationId, body, ct).ConfigureAwait(false)))
            .WithName("ApproveRegistration")
            .WithSummary("Confirm (or waitlist when full). Optionally start an Attendant or Member relationship; that needs People.Update.")
            .ProducesProblem(StatusCodes.Status409Conflict);
        me.MapPost("/{eventId:guid}/registrations/{registrationId:guid}/decline",
                async (Guid eventId, Guid registrationId, EventsService s, CancellationToken ct) =>
                    TypedResults.Ok(await s.DeclineAsync(eventId, registrationId, ct).ConfigureAwait(false)))
            .WithName("DeclineRegistration");
        me.MapPost("/{eventId:guid}/invitations", async (Guid eventId, InviteRequest body, EventsService s, CancellationToken ct) =>
                TypedResults.Ok(await s.InviteAsync(eventId, body, ct).ConfigureAwait(false)))
            .WithName("InviteToEvent").ProducesProblem(StatusCodes.Status409Conflict);

        var mc = manage.MapGroup("/courses").WithTags("Course management");
        mc.MapGet("/", async (CoursesService s, CancellationToken ct) => TypedResults.Ok(await s.StaffAsync(ct).ConfigureAwait(false)))
            .WithName("ListStaffCourses").WithSummary("Courses the caller manages or teaches.");
        mc.MapPost("/", async (SaveCourseRequest body, CoursesService s, CancellationToken ct) => TypedResults.Ok(await s.CreateAsync(body, ct).ConfigureAwait(false)))
            .WithName("CreateCourse").ProducesProblem(StatusCodes.Status400BadRequest);
        mc.MapPut("/{courseId:guid}", async (Guid courseId, SaveCourseRequest body, CoursesService s, CancellationToken ct) =>
                TypedResults.Ok(await s.UpdateAsync(courseId, body, ct).ConfigureAwait(false)))
            .WithName("UpdateCourse").ProducesProblem(StatusCodes.Status400BadRequest);
        mc.MapGet("/{courseId:guid}/enrolments", async (Guid courseId, CoursesService s, CancellationToken ct) =>
                TypedResults.Ok(await s.RosterAsync(courseId, ct).ConfigureAwait(false)))
            .WithName("ListCourseEnrolments").WithSummary("Roster, for course managers and the course's instructors.");
        mc.MapPost("/{courseId:guid}/enrolments", async (Guid courseId, EnrolRequest body, CoursesService s, CancellationToken ct) =>
                TypedResults.Ok(await s.EnrolAsync(courseId, body, ct).ConfigureAwait(false)))
            .WithName("EnrolInCourse").WithSummary("Enrol a person. An enrolment is not a relationship and grants no permissions.")
            .ProducesProblem(StatusCodes.Status409Conflict);
        mc.MapPut("/{courseId:guid}/enrolments/{enrolmentId:guid}",
                async (Guid courseId, Guid enrolmentId, ChangeEnrolmentRequest body, CoursesService s, CancellationToken ct) =>
                    TypedResults.Ok(await s.ChangeEnrolmentAsync(courseId, enrolmentId, body, ct).ConfigureAwait(false)))
            .WithName("ChangeEnrolment").ProducesProblem(StatusCodes.Status400BadRequest);

        return app;
    }
}
