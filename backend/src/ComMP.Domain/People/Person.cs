using ComMP.Domain.Common;

namespace ComMP.Domain.People;

/// <summary>The human record. May exist without a login (PEOPLE-01, D-22).</summary>
public sealed class Person : Entity
{
    private readonly List<ContactPoint> _contacts = [];

    private Person() { GivenName = FamilyName = PreferredLanguage = string.Empty; }

    public Person(Guid id, string givenName, string familyName, string preferredLanguage, DateTimeOffset createdAtUtc) : base(id)
    {
        GivenName = Guard.Required(givenName, nameof(GivenName), 100);
        FamilyName = Guard.Required(familyName, nameof(FamilyName), 100);
        PreferredLanguage = Guard.Required(preferredLanguage, nameof(PreferredLanguage), 10);
        CreatedAtUtc = Guard.Utc(createdAtUtc, nameof(createdAtUtc));
    }

    public string GivenName { get; private set; }

    public string FamilyName { get; private set; }

    public string DisplayName => $"{GivenName} {FamilyName}";

    public string PreferredLanguage { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public IReadOnlyList<ContactPoint> Contacts => _contacts;

    /// <summary>Branch that registered the person; scopes leads who have no relationship yet.</summary>
    public Guid? RegisteredBranchId { get; private set; }

    public void RegisterAt(Guid branchId) => RegisteredBranchId ??= branchId;

    /// <summary>How the person found the organization (PEOPLE-02), e.g. "Seminar", "Referral".</summary>
    public string? Source { get; private set; }

    public DateOnly? FirstContactOn { get; private set; }

    /// <summary>Staff member responsible for following up (PEOPLE-02).</summary>
    public Guid? ResponsiblePersonId { get; private set; }

    public DateOnly? NextFollowUpOn { get; private set; }

    /// <summary>Latest selections from follow-ups: option keys from the organization's configuration (PEOPLE-06).</summary>
    public string? Engagement { get; private set; }

    public string? ParticipationTendency { get; private set; }

    public string? DevelopmentStage { get; private set; }

    public DateTimeOffset? LastFollowUpAtUtc { get; private set; }

    public void UpdateTracking(string? source, DateOnly? firstContactOn, Guid? responsiblePersonId, DateOnly? nextFollowUpOn)
    {
        Source = Guard.Optional(source, nameof(Source), 100);
        FirstContactOn = firstContactOn;
        ResponsiblePersonId = responsiblePersonId;
        NextFollowUpOn = nextFollowUpOn;
    }

    /// <summary>Applies a confirmed follow-up to the profile card's current state.</summary>
    public void ApplyFollowUp(FollowUp followUp)
    {
        ArgumentNullException.ThrowIfNull(followUp);
        if (followUp.PersonId != Id)
        {
            throw new DomainException("validation", "The follow-up belongs to another person.");
        }

        Engagement = followUp.Engagement ?? Engagement;
        ParticipationTendency = followUp.ParticipationTendency ?? ParticipationTendency;
        DevelopmentStage = followUp.DevelopmentStage ?? DevelopmentStage;
        NextFollowUpOn = followUp.NextFollowUpOn;
        LastFollowUpAtUtc = followUp.RecordedAtUtc;
    }

    public void Rename(string givenName, string familyName)
    {
        GivenName = Guard.Required(givenName, nameof(GivenName), 100);
        FamilyName = Guard.Required(familyName, nameof(FamilyName), 100);
    }

    /// <summary>Adds a contact. Contacts are not unique across people: families may share one (D-27).</summary>
    public ContactPoint AddContact(ContactKind kind, string value, bool isPrimary)
    {
        var normalized = ContactPoint.Normalize(kind, value);
        var existing = _contacts.Find(c => c.Kind == kind && c.Value == normalized);
        if (existing is not null)
        {
            return existing;
        }

        var contact = new ContactPoint(Id, kind, normalized, isPrimary);
        _contacts.Add(contact);
        return contact;
    }
}
