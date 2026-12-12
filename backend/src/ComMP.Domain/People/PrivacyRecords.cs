using ComMP.Domain.Common;

namespace ComMP.Domain.People;

/// <summary>
/// Evidence that a privacy notice was presented (D-24). Not a legal basis and not consent.
/// </summary>
public sealed class PrivacyNoticeAcknowledgement : Entity
{
    private PrivacyNoticeAcknowledgement() { NoticeVersion = Language = string.Empty; }

    public PrivacyNoticeAcknowledgement(Guid personId, string noticeVersion, string language, DateTimeOffset acknowledgedAtUtc, Guid recordedByPersonId)
    {
        PersonId = personId;
        NoticeVersion = Guard.Required(noticeVersion, nameof(NoticeVersion), 32);
        Language = Guard.Required(language, nameof(Language), 10);
        AcknowledgedAtUtc = Guard.Utc(acknowledgedAtUtc, nameof(acknowledgedAtUtc));
        RecordedByPersonId = recordedByPersonId;
    }

    public Guid PersonId { get; private set; }

    public string NoticeVersion { get; private set; }

    public string Language { get; private set; }

    public DateTimeOffset AcknowledgedAtUtc { get; private set; }

    public Guid RecordedByPersonId { get; private set; }
}

/// <summary>
/// Purpose-specific consent (D-24), for example media publication. Optional consent is never a
/// condition of membership; withdrawal is kept as history.
/// </summary>
public sealed class ConsentRecord : Entity
{
    private ConsentRecord() { Purpose = Version = Language = string.Empty; }

    public ConsentRecord(Guid personId, string purpose, string version, string language, DateTimeOffset givenAtUtc, Guid recordedByPersonId)
    {
        PersonId = personId;
        Purpose = Guard.Required(purpose, nameof(Purpose), 64);
        Version = Guard.Required(version, nameof(Version), 32);
        Language = Guard.Required(language, nameof(Language), 10);
        GivenAtUtc = Guard.Utc(givenAtUtc, nameof(givenAtUtc));
        RecordedByPersonId = recordedByPersonId;
    }

    public Guid PersonId { get; private set; }

    /// <summary>For example media_publication or marketing_messages.</summary>
    public string Purpose { get; private set; }

    public string Version { get; private set; }

    public string Language { get; private set; }

    public DateTimeOffset GivenAtUtc { get; private set; }

    public Guid RecordedByPersonId { get; private set; }

    public DateTimeOffset? WithdrawnAtUtc { get; private set; }

    public bool IsActive => WithdrawnAtUtc is null;

    public void Withdraw(DateTimeOffset nowUtc)
    {
        if (WithdrawnAtUtc is not null)
        {
            throw new DomainException("conflict", "This consent is already withdrawn.");
        }

        WithdrawnAtUtc = Guard.Utc(nowUtc, nameof(nowUtc));
    }
}
