namespace ComMP.Application.Content;

/// <summary>Who publishes an item and how it is branded (D-17). Key is the organization's or sub-organization's slug.</summary>
public sealed record PublishingUnitDto(string Key, string Name, Guid? SubOrganizationId, string Primary, string OnPrimary, string Accent);

public sealed record MediaAssetDto(
    Guid Id,
    string AltText,
    int Width,
    int Height,
    string Creator,
    string Licence,
    string? LicenceDetail,
    IReadOnlyList<string> AllowedChannels,
    DateOnly? ReviewOn,
    string? EvidenceReference,
    DateTimeOffset UploadedAtUtc,
    string Url);

public sealed record SaveMediaRightsRequest(
    string AltText,
    string Creator,
    string Licence,
    string? LicenceDetail,
    IReadOnlyList<string> AllowedChannels,
    DateOnly? ReviewOn,
    string? EvidenceReference);

public sealed record SaveContentRequest(
    string Kind,
    Guid? SubOrganizationId,
    string Title,
    string? Body,
    string Language,
    string? Category,
    string? Quote,
    string? QuoteAuthor,
    string? SourceCredit,
    string TextLicence,
    string? CtaLabel,
    string? CtaUrl,
    Guid? EventId,
    Guid? ImageAssetId,
    IReadOnlyList<string> Channels,
    DateTimeOffset? PublishFromUtc,
    DateTimeOffset? PublishUntilUtc);

public sealed record ContentSummaryDto(
    Guid Id,
    string Kind,
    string Title,
    string Status,
    PublishingUnitDto Unit,
    IReadOnlyList<string> Channels,
    DateTimeOffset UpdatedAtUtc,
    DateTimeOffset? PublishedAtUtc);

public sealed record VariantDto(
    string Channel,
    string Caption,
    string? Hashtags,
    string Aspect,
    bool EditedByHand,
    DateTimeOffset UpdatedAtUtc,
    string? ImageUrl,
    string? OpenChannelUrl,
    string? RightsProblem);

public sealed record PublicationDto(string Channel, string Method, DateTimeOffset PublishedAtUtc, string? PublishedByName, string? ExternalUrl);

public sealed record ContentCapabilitiesDto(bool CanEdit, bool CanPublish);

public sealed record ContentDetailDto(
    Guid Id,
    string Kind,
    PublishingUnitDto Unit,
    string Title,
    string? Body,
    string Language,
    string? Category,
    string? Quote,
    string? QuoteAuthor,
    string? SourceCredit,
    string TextLicence,
    string? CtaLabel,
    string? CtaUrl,
    Guid? EventId,
    string? EventTitle,
    MediaAssetDto? Image,
    IReadOnlyList<string> Channels,
    DateTimeOffset? PublishFromUtc,
    DateTimeOffset? PublishUntilUtc,
    string Status,
    DateTimeOffset? PublishedAtUtc,
    string PublicUrl,
    IReadOnlyList<VariantDto> Variants,
    IReadOnlyList<PublicationDto> History,
    ContentCapabilitiesDto Capabilities);

public sealed record SaveVariantRequest(string Caption, string? Hashtags, string Aspect);

public sealed record MarkPublishedRequest(string? ExternalUrl);

public sealed record PublicImageDto(string Url, string AltText, string Credit, int Width, int Height);

/// <summary>A published item as the app feed and the public website show it.</summary>
public sealed record PublicContentDto(
    Guid Id,
    string Kind,
    PublishingUnitDto Unit,
    string Title,
    string? Body,
    string Language,
    string? Category,
    string? Quote,
    string? QuoteAuthor,
    string? SourceCredit,
    string? CtaLabel,
    string? CtaUrl,
    Guid? EventId,
    PublicImageDto? Image,
    DateTimeOffset PublishedAtUtc);
