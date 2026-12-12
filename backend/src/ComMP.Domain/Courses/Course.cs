using ComMP.Domain.Common;

namespace ComMP.Domain.Courses;

public enum CourseStatus
{
    Draft = 1,
    Open = 2,
    Closed = 3,
}

/// <summary>A course or program (COURSE-01): instructor, branch, schedule, capacity. Fees arrive with Finance.</summary>
public sealed class Course : Entity
{
    private Course() { Title = string.Empty; }

    public Course(
        Guid id, Guid organizationId, Guid branchId, Guid? subOrganizationId, string title, string? description, string? schedule,
        DateOnly startsOn, DateOnly? endsOn, int? capacity, Guid? instructorPersonId, DateTimeOffset createdAtUtc) : base(id)
    {
        Title = string.Empty;
        OrganizationId = organizationId;
        BranchId = branchId;
        SubOrganizationId = subOrganizationId;
        CreatedAtUtc = Guard.Utc(createdAtUtc, nameof(createdAtUtc));
        Status = CourseStatus.Open;
        Update(title, description, schedule, startsOn, endsOn, capacity, instructorPersonId);
    }

    public Guid OrganizationId { get; private set; }

    public Guid BranchId { get; private set; }

    public Guid? SubOrganizationId { get; private set; }

    public string Title { get; private set; }

    public string? Description { get; private set; }

    /// <summary>Human-readable schedule, e.g. "Tue/Thu 19:00–20:30".</summary>
    public string? Schedule { get; private set; }

    public DateOnly StartsOn { get; private set; }

    public DateOnly? EndsOn { get; private set; }

    public int? Capacity { get; private set; }

    public Guid? InstructorPersonId { get; private set; }

    public CourseStatus Status { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public void Update(string title, string? description, string? schedule, DateOnly startsOn, DateOnly? endsOn, int? capacity, Guid? instructorPersonId)
    {
        Title = Guard.Required(title, nameof(Title), 200);
        Description = Guard.Optional(description, nameof(Description), 4000);
        Schedule = Guard.Optional(schedule, nameof(Schedule), 200);
        if (endsOn is not null && endsOn < startsOn)
        {
            throw new DomainException("validation", "The course cannot end before it starts.");
        }

        if (capacity is < 1)
        {
            throw new DomainException("validation", "Capacity must be at least 1.");
        }

        StartsOn = startsOn;
        EndsOn = endsOn;
        Capacity = capacity;
        InstructorPersonId = instructorPersonId;
    }

    public void SetStatus(CourseStatus status) => Status = status;
}

public enum EnrolmentStatus
{
    Active = 1,
    Paused = 2,
    Completed = 3,
    Withdrawn = 4,
}

/// <summary>
/// Course participation (COURSE-02). Separate from organization membership: an enrolment is not a
/// relationship and grants no permissions (O-2; there is no Student type).
/// </summary>
public sealed class CourseEnrolment : Entity
{
    private CourseEnrolment() { }

    public CourseEnrolment(Guid id, Guid courseId, Guid personId, DateTimeOffset enrolledAtUtc, Guid enrolledByPersonId) : base(id)
    {
        CourseId = courseId;
        PersonId = personId;
        EnrolledAtUtc = Guard.Utc(enrolledAtUtc, nameof(enrolledAtUtc));
        EnrolledByPersonId = enrolledByPersonId;
        Status = EnrolmentStatus.Active;
    }

    public Guid CourseId { get; private set; }

    public Guid PersonId { get; private set; }

    public EnrolmentStatus Status { get; private set; }

    public DateTimeOffset EnrolledAtUtc { get; private set; }

    public Guid EnrolledByPersonId { get; private set; }

    public DateTimeOffset? StatusChangedAtUtc { get; private set; }

    public bool IsCurrent => Status is EnrolmentStatus.Active or EnrolmentStatus.Paused;

    public void ChangeStatus(EnrolmentStatus status, DateTimeOffset nowUtc)
    {
        Status = status;
        StatusChangedAtUtc = Guard.Utc(nowUtc, nameof(nowUtc));
    }
}
