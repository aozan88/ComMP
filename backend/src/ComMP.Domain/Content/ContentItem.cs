using ComMP.Domain.Common;

namespace ComMP.Domain.Content;

public enum ContentKind
{
    Article = 1,
    DailyQuote = 2,
    EventPromo = 3,
    Prompt = 4,
}

public enum ContentStatus
{
    Draft = 1,
    Published = 2,
    Archived = 3,
}

/// <summary>The fields an editor writes once; channel variants are derived from them.</summary>
public sealed record ContentFields(
    ContentKind Kind,
    Guid? SubOrganizationId,
    string Title,
    string? Body,
    string Language,
    string? Category,
    string? Quote,
    string? QuoteAuthor,
    string? SourceCredit,
    LicenceBasis TextLicence,
    string? CtaLabel,
    string? CtaUrl,
    Guid? EventId,
    Guid? ImageAssetId,
    IReadOnlyList<Channel> Channels,
    DateTimeOffset? PublishFromUtc,
    DateTimeOffset? PublishUntilUtc);

/// <summary>
/// One canonical content item (CONTENT-01, ARCHITECTURE §8): the source of truth for every channel.
/// The publishing unit is the organization or one sub-organization (GEA); branding follows it (D-17).
/// </summary>
public sealed class ContentItem : Entity
{
    private ContentItem() { Title = Language = string.Empty; Channels = []; }

    public ContentItem(Guid id, Guid organizationId, ContentFields fields, Guid? createdByPersonId, DateTimeOffset nowUtc) : base(id)
    {
        OrganizationId = organizationId;
        CreatedByPersonId = createdByPersonId;
        CreatedAtUtc = Guard.Utc(nowUtc, nameof(nowUtc));
        Status = ContentStatus.Draft;
        Title = Language = string.Empty;
        Channels = [];
        Update(fields, nowUtc);
    }

    public Guid OrganizationId { get; private set; }

    /// <summary>Publishing unit: null is the organization itself, otherwise a sub-organization (D-17).</summary>
    public Guid? SubOrganizationId { get; private set; }

    public ContentKind Kind { get; private set; }

    public string Title { get; private set; }

    public string? Body { get; private set; }

    public string Language { get; private set; }

    public string? Category { get; private set; }

    public string? Quote { get; private set; }

    public string? QuoteAuthor { get; private set; }

    /// <summary>Source and credit for the text (D-26), shown with the item.</summary>
    public string? SourceCredit { get; private set; }

    public LicenceBasis TextLicence { get; private set; }

    public string? CtaLabel { get; private set; }

    public string? CtaUrl { get; private set; }

    public Guid? EventId { get; private set; }

    public Guid? ImageAssetId { get; private set; }

    public List<Channel> Channels { get; private set; }

    public DateTimeOffset? PublishFromUtc { get; private set; }

    public DateTimeOffset? PublishUntilUtc { get; private set; }

    public ContentStatus Status { get; private set; }

    public DateTimeOffset? PublishedAtUtc { get; private set; }

    public Guid? PublishedByPersonId { get; private set; }

    public Guid? CreatedByPersonId { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset UpdatedAtUtc { get; private set; }

    public void Update(ContentFields f, DateTimeOffset nowUtc)
    {
        ArgumentNullException.ThrowIfNull(f);
        if (Status == ContentStatus.Archived)
        {
            throw new DomainException("conflict", "An archived item cannot be edited.");
        }

        Kind = f.Kind;
        SubOrganizationId = f.SubOrganizationId;
        Title = Guard.Required(f.Title, nameof(Title), 150);
        Body = Guard.Optional(f.Body, nameof(Body), 4000);
        Language = Guard.Required(f.Language, nameof(Language), 8).ToLowerInvariant();
        Category = Guard.Optional(f.Category, nameof(Category), 50);
        Quote = Guard.Optional(f.Quote, nameof(Quote), 500);
        QuoteAuthor = Guard.Optional(f.QuoteAuthor, "Quote author", 150);
        SourceCredit = Guard.Optional(f.SourceCredit, "Source", 300);
        TextLicence = f.TextLicence;
        CtaLabel = Guard.Optional(f.CtaLabel, "Call to action", 60);
        CtaUrl = Guard.Optional(f.CtaUrl, "Call to action link", 500);
        EventId = f.EventId;
        ImageAssetId = f.ImageAssetId;
        PublishFromUtc = f.PublishFromUtc is { } from ? Guard.Utc(from, nameof(f.PublishFromUtc)) : null;
        PublishUntilUtc = f.PublishUntilUtc is { } until ? Guard.Utc(until, nameof(f.PublishUntilUtc)) : null;
        if (f.Channels.Count == 0)
        {
            throw new DomainException("validation", "Choose at least one channel.");
        }

        Channels = f.Channels.Distinct().Order().ToList();

        if (Kind == ContentKind.DailyQuote && (Quote is null || QuoteAuthor is null || SourceCredit is null))
        {
            throw new DomainException("validation", "A daily quote needs the quote, who said it and its source (D-26).");
        }

        if (Kind == ContentKind.EventPromo && EventId is null)
        {
            throw new DomainException("validation", "An event promo needs an event.");
        }

        if (CtaUrl is not null && !IsSafeLink(CtaUrl))
        {
            throw new DomainException("validation", "The link must start with https:// or /.");
        }

        if ((CtaUrl is null) != (CtaLabel is null))
        {
            throw new DomainException("validation", "A call to action needs both a label and a link.");
        }

        if (PublishUntilUtc is { } u && PublishFromUtc is { } fr && u <= fr)
        {
            throw new DomainException("validation", "The end of the publication window must be after its start.");
        }

        UpdatedAtUtc = nowUtc;
    }

    public void Publish(Guid? personId, DateTimeOffset nowUtc)
    {
        if (Status == ContentStatus.Archived)
        {
            throw new DomainException("conflict", "An archived item cannot be published.");
        }

        Status = ContentStatus.Published;
        PublishedAtUtc ??= nowUtc;
        PublishedByPersonId ??= personId;
        UpdatedAtUtc = nowUtc;
    }

    public void Archive(DateTimeOffset nowUtc)
    {
        Status = ContentStatus.Archived;
        UpdatedAtUtc = nowUtc;
    }

    /// <summary>Published, inside its window, and meant for this owned channel.</summary>
    public bool IsLiveOn(Channel channel, DateTimeOffset nowUtc) =>
        Status == ContentStatus.Published && Channels.Contains(channel)
        && (PublishFromUtc is null || PublishFromUtc <= nowUtc) && (PublishUntilUtc is null || PublishUntilUtc > nowUtc);

    private static bool IsSafeLink(string url) =>
        (url.StartsWith('/') && !url.StartsWith("//", StringComparison.Ordinal))
        || (Uri.TryCreate(url, UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttps);
}
