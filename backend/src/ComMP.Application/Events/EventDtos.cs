namespace ComMP.Application.Events;

public sealed record EventDto(
    Guid Id,
    string Type,
    string Title,
    string? Description,
    string? Location,
    DateTimeOffset StartsAtUtc,
    DateTimeOffset? EndsAtUtc,
    string Visibility,
    string RegistrationMode,
    int? Capacity,
    int ConfirmedCount,
    int? SeatsLeft,
    string Status,
    Guid? BranchId,
    string? BranchName,
    Guid? SubOrganizationId,
    string? SubOrganizationName,
    Guid? CourseId,
    string? CourseTitle,
    string? MyRegistrationStatus);

public sealed record SaveEventRequest(
    string Type,
    string Title,
    string? Description,
    string? Location,
    DateTimeOffset StartsAtUtc,
    DateTimeOffset? EndsAtUtc,
    string Visibility,
    string RegistrationMode,
    int? Capacity,
    Guid? BranchId,
    Guid? SubOrganizationId,
    Guid? CourseId,
    bool Publish);

public sealed record RegistrationDto(
    Guid Id,
    Guid PersonId,
    string PersonName,
    string Status,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc,
    IReadOnlyList<string> Relationships);

public sealed record MyRegistrationDto(Guid RegistrationId, string Status, EventDto Event);

public sealed record ApproveRegistrationRequest(string? GrantRelationship);

public sealed record InviteRequest(Guid PersonId);

/// <summary>A guest's participation request without an account (MVP_SCOPE §7 step 2).</summary>
public sealed record GuestEventRequest(string GivenName, string FamilyName, string? Email, string? Phone, bool PrivacyNoticeAcknowledged);

public sealed record GuestEventRequestAccepted(string Message);
