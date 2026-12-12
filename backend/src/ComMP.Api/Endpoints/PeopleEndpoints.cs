using ComMP.Application.People;

namespace ComMP.Api.Endpoints;

internal static class PeopleEndpoints
{
    public static IEndpointRouteBuilder MapPeopleEndpoints(this IEndpointRouteBuilder app)
    {
        var people = app.MapGroup("/api/people").WithTags("People").RequireAuthorization()
            .ProducesProblem(StatusCodes.Status403Forbidden);

        people.MapGet("/", async (string? search, string? engagement, bool? dueOnly, int? take, PeopleService s, CancellationToken ct) =>
                TypedResults.Ok(await s.ListAsync(search, engagement, dueOnly ?? false, take, ct).ConfigureAwait(false)))
            .WithName("ListPeople")
            .WithSummary("People visible in the caller's People.Read scopes; search by name or contact, filter by engagement or due follow-up.");
        people.MapPost("/", async (CreatePersonRequest body, PeopleService s, CancellationToken ct) =>
                TypedResults.Ok(await s.CreateAsync(body, ct).ConfigureAwait(false)))
            .WithName("CreatePerson")
            .WithSummary("Register a person at a branch (default: the active branch). Needs People.Update there. Audited.")
            .ProducesProblem(StatusCodes.Status400BadRequest);
        people.MapGet("/follow-up-options", (string? language, PeopleService s) => TypedResults.Ok(s.GetOptions(language)))
            .WithName("GetFollowUpOptions")
            .WithSummary("The organization's configured follow-up choices with labels in the requested language.");
        people.MapGet("/{personId:guid}", async (Guid personId, PeopleService s, CancellationToken ct) =>
                TypedResults.Ok(await s.CardAsync(personId, ct).ConfigureAwait(false)))
            .WithName("GetPersonCard")
            .WithSummary("Profile card: contacts, relationships, tracking fields, privacy records and the caller's capabilities.")
            .ProducesProblem(StatusCodes.Status404NotFound);
        people.MapPut("/{personId:guid}/tracking", async (Guid personId, UpdateTrackingRequest body, PeopleService s, CancellationToken ct) =>
                TypedResults.Ok(await s.UpdateTrackingAsync(personId, body, ct).ConfigureAwait(false)))
            .WithName("UpdatePersonTracking").WithSummary("Update source, first contact, responsible staff and next follow-up. Audited.")
            .ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status400BadRequest);
        people.MapGet("/{personId:guid}/follow-ups", async (Guid personId, PeopleService s, CancellationToken ct) =>
                TypedResults.Ok(await s.FollowUpsAsync(personId, ct).ConfigureAwait(false)))
            .WithName("ListFollowUps").WithSummary("Follow-up history. Private notes are never included; see the private-note call.")
            .ProducesProblem(StatusCodes.Status404NotFound);
        people.MapPost("/{personId:guid}/follow-ups/preview",
                async (Guid personId, FollowUpSelectionsRequest body, string? language, PeopleService s, CancellationToken ct) =>
                    TypedResults.Ok(await s.PreviewAsync(personId, body, language, ct).ConfigureAwait(false)))
            .WithName("PreviewFollowUpNote").WithSummary("Suggest a note built only from the selected facts. Nothing is saved.")
            .ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status400BadRequest);
        people.MapPost("/{personId:guid}/follow-ups", async (Guid personId, RecordFollowUpRequest body, PeopleService s, CancellationToken ct) =>
                TypedResults.Ok(await s.RecordFollowUpAsync(personId, body, ct).ConfigureAwait(false)))
            .WithName("RecordFollowUp").WithSummary("Save a follow-up with the confirmed or edited note. Audited.")
            .ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status400BadRequest);
        people.MapGet("/{personId:guid}/follow-ups/{followUpId:guid}/private-note",
                async (Guid personId, Guid followUpId, PeopleService s, CancellationToken ct) =>
                    TypedResults.Ok(await s.PrivateNoteAsync(personId, followUpId, ct).ConfigureAwait(false)))
            .WithName("GetPrivateNote").WithSummary("Read a restricted note. Needs People.RestrictedNotes.Read. Every read is audited.")
            .ProducesProblem(StatusCodes.Status404NotFound);
        people.MapPost("/{personId:guid}/privacy-acknowledgements", async (Guid personId, PeopleService s, CancellationToken ct) =>
                TypedResults.Ok(await s.AcknowledgePrivacyNoticeAsync(personId, ct).ConfigureAwait(false)))
            .WithName("AcknowledgePrivacyNotice").WithSummary("Record that the current privacy notice was presented (D-24). Not consent.")
            .ProducesProblem(StatusCodes.Status404NotFound);
        people.MapPost("/{personId:guid}/consents", async (Guid personId, RecordConsentRequest body, PeopleService s, CancellationToken ct) =>
                TypedResults.Ok(await s.RecordConsentAsync(personId, body, ct).ConfigureAwait(false)))
            .WithName("RecordConsent").WithSummary("Record optional, purpose-specific consent (D-24). Audited.")
            .ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status409Conflict);
        people.MapDelete("/{personId:guid}/consents/{consentId:guid}",
                async (Guid personId, Guid consentId, PeopleService s, CancellationToken ct) =>
                    TypedResults.Ok(await s.WithdrawConsentAsync(personId, consentId, ct).ConfigureAwait(false)))
            .WithName("WithdrawConsent").WithSummary("Withdraw a consent; it stays in the history. Audited.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }
}
