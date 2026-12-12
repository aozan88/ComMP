using System.Globalization;
using System.Text;
using ComMP.Domain.Content;

namespace ComMP.Application.Content;

/// <summary>Event details shown in an event promo's captions.</summary>
public sealed record PromoEvent(string Title, DateTimeOffset StartsAtLocal, string? Location);

/// <summary>
/// Builds each external channel's caption from the canonical item without AI and without rewriting
/// (ARCHITECTURE §8): the editor writes once, ComMP adapts the layout per channel, the editor may edit.
/// </summary>
public static class CaptionComposer
{
    public static AspectRatio DefaultAspect(Channel channel) => channel switch
    {
        Channel.Instagram => AspectRatio.Portrait,
        Channel.Facebook => AspectRatio.Landscape,
        _ => AspectRatio.Square,
    };

    public static string Caption(ContentItem item, Channel channel, string publicUrl, PromoEvent? promo)
    {
        ArgumentNullException.ThrowIfNull(item);
        var w = Words.For(item.Language);
        var sb = new StringBuilder();
        var whatsApp = channel == Channel.WhatsApp;

        sb.AppendLine(whatsApp ? $"*{item.Title}*" : item.Title);
        if (item.Quote is not null)
        {
            sb.AppendLine().Append('“').Append(item.Quote).AppendLine("”");
            sb.Append("— ").AppendLine(item.QuoteAuthor);
        }

        if (promo is not null)
        {
            sb.AppendLine().Append("🗓 ").AppendLine(promo.StartsAtLocal.ToString(w.DateFormat, w.Culture));
            if (promo.Location is not null)
            {
                sb.Append("📍 ").AppendLine(promo.Location);
            }
        }

        if (item.Body is not null)
        {
            var body = whatsApp && item.Body.Length > 300 ? string.Concat(item.Body.AsSpan(0, 297).TrimEnd(), "…") : item.Body;
            sb.AppendLine().AppendLine(body);
        }

        if (item.SourceCredit is not null)
        {
            sb.AppendLine().Append(w.Source).Append(": ").AppendLine(item.SourceCredit);
        }

        // Instagram captions cannot hold a clickable link; the others link to the item's public page.
        var link = item.CtaUrl is { } cta && cta.StartsWith("https://", StringComparison.Ordinal) ? cta : publicUrl;
        sb.AppendLine();
        if (channel == Channel.Instagram)
        {
            sb.AppendLine(item.CtaLabel is null ? w.LinkInBio : $"{item.CtaLabel}: {w.LinkInBio}");
        }
        else
        {
            sb.AppendLine(item.CtaLabel is null ? link : $"{item.CtaLabel}: {link}");
        }

        return sb.ToString().TrimEnd();
    }

    public static string? Hashtags(ContentItem item, Channel channel, IEnumerable<string> productTags, IEnumerable<string> unitTags)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (channel == Channel.WhatsApp)
        {
            return null;
        }

        var tags = productTags.Concat(unitTags).Append(item.Category ?? string.Empty)
            .Select(Tag).Where(t => t.Length > 1).Distinct(StringComparer.Ordinal).ToList();
        return tags.Count == 0 ? null : string.Join(' ', tags);
    }

    private static string Tag(string raw)
    {
        var letters = raw.Where(char.IsLetterOrDigit).ToArray();
        return letters.Length == 0 ? string.Empty : "#" + new string(letters).ToLower(CultureInfo.InvariantCulture);
    }

    private sealed record Words(CultureInfo Culture, string Source, string LinkInBio, string DateFormat)
    {
        public static Words For(string language) => language switch
        {
            "de" => new(CultureInfo.GetCultureInfo("de-DE"), "Quelle", "Link in der Bio", "dddd, d. MMMM yyyy, HH:mm"),
            _ => new(CultureInfo.GetCultureInfo("tr-TR"), "Kaynak", "Bağlantı profilde", "d MMMM yyyy dddd, HH:mm"),
        };
    }
}
