using ComMP.Domain.Common;

namespace ComMP.Domain.Events;

public enum RegistrationStatus
{
    /// <summary>Staff invited the person (invite-only or referral events); they have not accepted yet.</summary>
    Invited = 1,

    /// <summary>Waiting for staff approval.</summary>
    Requested = 2,

    Confirmed = 3,
    Waitlisted = 4,
    Declined = 5,
    Cancelled = 6,
}

/// <summary>One person's place in one event (EVT-03/04). At most one registration per person and event.</summary>
public sealed class EventRegistration : Entity
{
    private EventRegistration() { }

    public EventRegistration(Guid id, Guid eventId, Guid personId, RegistrationStatus status, DateTimeOffset nowUtc, Guid? invitedByPersonId = null)
        : base(id)
    {
        EventId = eventId;
        PersonId = personId;
        Status = status;
        CreatedAtUtc = Guard.Utc(nowUtc, nameof(nowUtc));
        UpdatedAtUtc = CreatedAtUtc;
        InvitedByPersonId = invitedByPersonId;
    }

    public Guid EventId { get; private set; }

    public Guid PersonId { get; private set; }

    public RegistrationStatus Status { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    /// <summary>Also the waitlist order: the earliest waitlisted moves up first.</summary>
    public DateTimeOffset UpdatedAtUtc { get; private set; }

    public Guid? InvitedByPersonId { get; private set; }

    public Guid? DecidedByPersonId { get; private set; }

    public bool IsActive => Status is RegistrationStatus.Requested or RegistrationStatus.Confirmed or RegistrationStatus.Waitlisted;

    public void MoveTo(RegistrationStatus status, DateTimeOffset nowUtc, Guid? decidedBy = null)
    {
        Status = status;
        UpdatedAtUtc = Guard.Utc(nowUtc, nameof(nowUtc));
        DecidedByPersonId = decidedBy ?? DecidedByPersonId;
    }
}
