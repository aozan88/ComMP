using ComMP.Domain.Common;

namespace ComMP.Domain.Content;

public enum AspectRatio
{
    Square = 1,
    Portrait = 2,
    Landscape = 3,
}

public enum PublicationMethod
{
    Native = 1,
    Manual = 2,
}

/// <summary>
/// How one item looks on one external channel (ARCHITECTURE §8): caption, hashtags and crop may
/// differ from the canonical item. In Demo-1 every external channel is published by hand from a package.
/// </summary>
public sealed class ChannelVariant : Entity
{
    private ChannelVariant() { Caption = string.Empty; }

    public ChannelVariant(Guid id, Guid contentItemId, Channel channel, string caption, string? hashtags, AspectRatio aspect, DateTimeOffset nowUtc)
        : base(id)
    {
        if (channel is Channel.App or Channel.Website)
        {
            throw new DomainException("validation", "App and website use the canonical item; they have no variant.");
        }

        ContentItemId = contentItemId;
        Channel = channel;
        Caption = string.Empty;
        Edit(caption, hashtags, aspect, nowUtc);
    }

    public Guid ContentItemId { get; private set; }

    public Channel Channel { get; private set; }

    public string Caption { get; private set; }

    public string? Hashtags { get; private set; }

    public AspectRatio Aspect { get; private set; }

    /// <summary>True once an editor changed the generated text; regenerating then leaves it alone.</summary>
    public bool EditedByHand { get; private set; }

    public DateTimeOffset UpdatedAtUtc { get; private set; }

    public void Edit(string caption, string? hashtags, AspectRatio aspect, DateTimeOffset nowUtc, bool byHand = false)
    {
        Caption = Guard.Required(caption, nameof(Caption), 2200);
        Hashtags = Guard.Optional(hashtags, nameof(Hashtags), 300);
        Aspect = aspect;
        EditedByHand |= byHand;
        UpdatedAtUtc = nowUtc;
    }
}

/// <summary>Publishing history: one row each time an item went out on a channel, natively or by hand.</summary>
public sealed class PublicationRecord : Entity
{
    private PublicationRecord() { }

    public PublicationRecord(Guid id, Guid contentItemId, Channel channel, PublicationMethod method, Guid? personId, DateTimeOffset atUtc, string? externalUrl)
        : base(id)
    {
        ContentItemId = contentItemId;
        Channel = channel;
        Method = method;
        PublishedByPersonId = personId;
        PublishedAtUtc = Guard.Utc(atUtc, nameof(atUtc));
        ExternalUrl = Guard.Optional(externalUrl, "Post link", 500);
        if (ExternalUrl is not null && !(Uri.TryCreate(ExternalUrl, UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttps))
        {
            throw new DomainException("validation", "The post link must start with https://.");
        }
    }

    public Guid ContentItemId { get; private set; }

    public Channel Channel { get; private set; }

    public PublicationMethod Method { get; private set; }

    public Guid? PublishedByPersonId { get; private set; }

    public DateTimeOffset PublishedAtUtc { get; private set; }

    public string? ExternalUrl { get; private set; }
}
