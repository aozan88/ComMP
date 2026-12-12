namespace ComMP.Application.Content;

/// <summary>Per-product content settings (deployments/&lt;product&gt;/appsettings, section "Content").</summary>
public sealed class ContentOptions
{
    public const string SectionName = "Content";

    /// <summary>Branding per publishing unit, keyed by the organization's or sub-organization's slug (D-17).</summary>
    public Dictionary<string, PublishingUnitBrand> PublishingUnits { get; init; } = new(StringComparer.Ordinal);

    /// <summary>Base URL of the public website, used in captions and packages.</summary>
    public string PublicSiteUrl { get; set; } = "http://localhost:5173";

    /// <summary>Hashtags added to every external variant of this product.</summary>
    public List<string> DefaultHashtags { get; init; } = [];
}

public sealed class PublishingUnitBrand
{
    public string DisplayName { get; set; } = string.Empty;

    public string Primary { get; set; } = "#333333";

    public string OnPrimary { get; set; } = "#FFFFFF";

    public string Accent { get; set; } = "#999999";

    public List<string> Hashtags { get; init; } = [];

    /// <summary>Where an editor opens the channel to post by hand, by channel name (e.g. "Instagram").</summary>
    public Dictionary<string, string> ChannelLinks { get; init; } = new(StringComparer.Ordinal);
}
