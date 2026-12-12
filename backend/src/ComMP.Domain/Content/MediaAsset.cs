using ComMP.Domain.Common;

namespace ComMP.Domain.Content;

/// <summary>The rights basis for using a piece of media or text in public (D-26).</summary>
public enum LicenceBasis
{
    OwnWork = 1,
    WrittenPermission = 2,
    PublicDomain = 3,
    CreativeCommons = 4,
    Licensed = 5,
}

/// <summary>Where content can appear. App and Website are owned channels; the rest are published by hand in Demo-1.</summary>
public enum Channel
{
    App = 1,
    Website = 2,
    Instagram = 3,
    Facebook = 4,
    WhatsApp = 5,
}

/// <summary>
/// An uploaded image (CONTENT media, D-11/D-26). The original is kept private; public renditions are
/// re-encoded without metadata (no EXIF or location). Object keys are random and server-generated.
/// </summary>
public sealed class MediaAsset : Entity
{
    private MediaAsset() { StorageKey = ContentType = Creator = AltText = string.Empty; AllowedChannels = []; }

    public MediaAsset(Guid id, Guid organizationId, string storageKey, string contentType, int width, int height, long sizeBytes, string altText,
        MediaRights rights, Guid? uploadedByPersonId, DateTimeOffset uploadedAtUtc) : base(id)
    {
        OrganizationId = organizationId;
        StorageKey = Guard.Required(storageKey, nameof(StorageKey), 200);
        ContentType = Guard.Required(contentType, nameof(ContentType), 50);
        Width = width;
        Height = height;
        SizeBytes = sizeBytes;
        AltText = Guard.Required(altText, "Alt text", 300);
        UploadedByPersonId = uploadedByPersonId;
        UploadedAtUtc = Guard.Utc(uploadedAtUtc, nameof(uploadedAtUtc));
        Creator = string.Empty;
        AllowedChannels = [];
        SetRights(rights);
    }

    public Guid OrganizationId { get; private set; }

    public string StorageKey { get; private set; }

    public string ContentType { get; private set; }

    public int Width { get; private set; }

    public int Height { get; private set; }

    public long SizeBytes { get; private set; }

    public string AltText { get; private set; }

    public string Creator { get; private set; }

    public LicenceBasis Licence { get; private set; }

    public string? LicenceDetail { get; private set; }

    public List<Channel> AllowedChannels { get; private set; }

    public DateOnly? ReviewOn { get; private set; }

    public string? EvidenceReference { get; private set; }

    public Guid? UploadedByPersonId { get; private set; }

    public DateTimeOffset UploadedAtUtc { get; private set; }

    public void SetRights(MediaRights rights)
    {
        ArgumentNullException.ThrowIfNull(rights);
        Creator = Guard.Required(rights.Creator, "Creator or source", 200);
        Licence = rights.Licence;
        LicenceDetail = Guard.Optional(rights.LicenceDetail, "Licence detail", 300);
        if (rights.AllowedChannels.Count == 0)
        {
            throw new DomainException("validation", "Choose at least one channel the media may be used on.");
        }

        AllowedChannels = rights.AllowedChannels.Distinct().Order().ToList();
        ReviewOn = rights.ReviewOn;
        EvidenceReference = Guard.Optional(rights.EvidenceReference, "Evidence reference", 300);
        if (Licence is LicenceBasis.WrittenPermission or LicenceBasis.Licensed && EvidenceReference is null)
        {
            throw new DomainException("validation", "Permission or licence needs an evidence reference.");
        }
    }

    /// <summary>Why the media may not be used on a channel today, or null when it may (D-26).</summary>
    public string? RightsProblem(Channel channel, DateOnly today)
    {
        if (!AllowedChannels.Contains(channel))
        {
            return $"The image rights do not allow {channel}.";
        }

        return ReviewOn is { } review && review < today ? "The image rights review date has passed." : null;
    }
}

public sealed record MediaRights(string Creator, LicenceBasis Licence, string? LicenceDetail, IReadOnlyList<Channel> AllowedChannels, DateOnly? ReviewOn,
    string? EvidenceReference);
