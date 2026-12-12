using ComMP.Domain.Common;

namespace ComMP.Domain.People;

/// <summary>
/// A quick follow-up (PEOPLE-03/04): staff-selected facts plus the note the staff member confirmed
/// or edited. The private note is field-level restricted (PEOPLE-07). Payment state is never part
/// of a follow-up (D-07).
/// </summary>
public sealed class FollowUp : Entity
{
    private List<string> _observations = [];

    private FollowUp() { Summary = string.Empty; }

    public FollowUp(
        Guid id,
        Guid personId,
        Guid authorPersonId,
        Guid? branchId,
        DateTimeOffset recordedAtUtc,
        DateOnly contactedOn,
        string? engagement,
        string? participationTendency,
        string? developmentStage,
        string? action,
        IEnumerable<string> observations,
        DateOnly? nextFollowUpOn,
        string summary,
        string? privateNote) : base(id)
    {
        PersonId = personId;
        AuthorPersonId = authorPersonId;
        BranchId = branchId;
        RecordedAtUtc = Guard.Utc(recordedAtUtc, nameof(recordedAtUtc));
        ContactedOn = contactedOn;
        Engagement = Guard.Optional(engagement, nameof(Engagement), 64);
        ParticipationTendency = Guard.Optional(participationTendency, nameof(ParticipationTendency), 64);
        DevelopmentStage = Guard.Optional(developmentStage, nameof(DevelopmentStage), 64);
        Action = Guard.Optional(action, nameof(Action), 64);
        _observations = observations?.Select(o => Guard.Required(o, "Observation", 64)).Distinct(StringComparer.Ordinal).ToList() ?? [];
        NextFollowUpOn = nextFollowUpOn;
        Summary = Guard.Required(summary, nameof(Summary), 2000);
        PrivateNote = Guard.Optional(privateNote, nameof(PrivateNote), 4000);

        if (nextFollowUpOn is not null && nextFollowUpOn < contactedOn)
        {
            throw new DomainException("validation", "The next follow-up date cannot be before the contact date.");
        }
    }

    public Guid PersonId { get; private set; }

    public Guid AuthorPersonId { get; private set; }

    /// <summary>The author's active branch when recording, for scope and audit.</summary>
    public Guid? BranchId { get; private set; }

    public DateTimeOffset RecordedAtUtc { get; private set; }

    public DateOnly ContactedOn { get; private set; }

    public string? Engagement { get; private set; }

    public string? ParticipationTendency { get; private set; }

    public string? DevelopmentStage { get; private set; }

    public string? Action { get; private set; }

    public IReadOnlyList<string> Observations => _observations;

    public DateOnly? NextFollowUpOn { get; private set; }

    /// <summary>The note shown to staff who can read the person: generated, then confirmed or edited.</summary>
    public string Summary { get; private set; }

    /// <summary>Restricted to People.RestrictedNotes.Read; every read is audited.</summary>
    public string? PrivateNote { get; private set; }

    public bool HasPrivateNote => PrivateNote is not null;
}
