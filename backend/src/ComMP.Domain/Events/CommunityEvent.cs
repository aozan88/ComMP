using ComMP.Domain.Common;

namespace ComMP.Domain.Events;

/// <summary>Who can see an event (EVT-02).</summary>
public enum EventVisibility
{
    /// <summary>Anyone, including guests without an account.</summary>
    Public = 1,

    /// <summary>People with an active relationship with the organization.</summary>
    Private = 2,

    /// <summary>Only people who were invited or referred.</summary>
    Referral = 3,
}

/// <summary>How people join (EVT-03).</summary>
public enum RegistrationMode
{
    Open = 1,
    RequestApproval = 2,
    InviteOnly = 3,
    MemberOnly = 4,
}

public enum EventStatus
{
    Draft = 1,
    Published = 2,
    Cancelled = 3,
}

/// <summary>
/// An event (EVT-01…05). Type is a configurable key (seminar, workshop, camp …). Confirmed seats are
/// counted on the event so capacity is enforced with optimistic concurrency.
/// </summary>
public sealed class CommunityEvent : Entity
{
    private CommunityEvent() { Title = Type = string.Empty; }

    public CommunityEvent(
        Guid id,
        Guid organizationId,
        Guid? branchId,
        Guid? subOrganizationId,
        Guid? courseId,
        string type,
        string title,
        string? description,
        string? location,
        DateTimeOffset startsAtUtc,
        DateTimeOffset? endsAtUtc,
        EventVisibility visibility,
        RegistrationMode registrationMode,
        int? capacity,
        Guid createdByPersonId,
        DateTimeOffset createdAtUtc) : base(id)
    {
        Title = Type = string.Empty;
        OrganizationId = organizationId;
        BranchId = branchId;
        SubOrganizationId = subOrganizationId;
        CourseId = courseId;
        CreatedByPersonId = createdByPersonId;
        CreatedAtUtc = Guard.Utc(createdAtUtc, nameof(createdAtUtc));
        Status = EventStatus.Draft;
        Update(type, title, description, location, startsAtUtc, endsAtUtc, visibility, registrationMode, capacity);
    }

    public Guid OrganizationId { get; private set; }

    public Guid? BranchId { get; private set; }

    public Guid? SubOrganizationId { get; private set; }

    public Guid? CourseId { get; private set; }

    public string Type { get; private set; }

    public string Title { get; private set; }

    public string? Description { get; private set; }

    public string? Location { get; private set; }

    public DateTimeOffset StartsAtUtc { get; private set; }

    public DateTimeOffset? EndsAtUtc { get; private set; }

    public EventVisibility Visibility { get; private set; }

    public RegistrationMode RegistrationMode { get; private set; }

    /// <summary>Null means unlimited.</summary>
    public int? Capacity { get; private set; }

    public int ConfirmedCount { get; private set; }

    public EventStatus Status { get; private set; }

    public Guid CreatedByPersonId { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public bool HasFreeSeat => Capacity is null || ConfirmedCount < Capacity;

    public void Update(
        string type, string title, string? description, string? location, DateTimeOffset startsAtUtc, DateTimeOffset? endsAtUtc,
        EventVisibility visibility, RegistrationMode registrationMode, int? capacity)
    {
        if (Status == EventStatus.Cancelled)
        {
            throw new DomainException("conflict", "A cancelled event cannot be changed.");
        }

        Type = Guard.Required(type, nameof(Type), 32);
        Title = Guard.Required(title, nameof(Title), 200);
        Description = Guard.Optional(description, nameof(Description), 4000);
        Location = Guard.Optional(location, nameof(Location), 200);
        StartsAtUtc = Guard.Utc(startsAtUtc, nameof(startsAtUtc));
        EndsAtUtc = endsAtUtc is { } end ? Guard.Utc(end, nameof(endsAtUtc)) : null;
        if (EndsAtUtc is not null && EndsAtUtc < StartsAtUtc)
        {
            throw new DomainException("validation", "The event cannot end before it starts.");
        }

        if (capacity is < 1)
        {
            throw new DomainException("validation", "Capacity must be at least 1.");
        }

        if (capacity is not null && capacity < ConfirmedCount)
        {
            throw new DomainException("conflict", "Capacity cannot go below the confirmed registrations.");
        }

        Visibility = visibility;
        RegistrationMode = registrationMode;
        Capacity = capacity;
    }

    public void Publish()
    {
        if (Status == EventStatus.Cancelled)
        {
            throw new DomainException("conflict", "A cancelled event cannot be published.");
        }

        Status = EventStatus.Published;
    }

    public void Cancel() => Status = EventStatus.Cancelled;

    /// <summary>Takes a seat if one is free. Callers save with the concurrency token, so two requests cannot take the last seat.</summary>
    public bool TryTakeSeat()
    {
        if (!HasFreeSeat)
        {
            return false;
        }

        ConfirmedCount++;
        return true;
    }

    public void ReleaseSeat()
    {
        if (ConfirmedCount > 0)
        {
            ConfirmedCount--;
        }
    }
}
