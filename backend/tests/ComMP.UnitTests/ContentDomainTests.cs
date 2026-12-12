using System.Text;
using ComMP.Application.Content;
using ComMP.Domain.Common;
using ComMP.Domain.Content;
using ComMP.Infrastructure.Media;
using SkiaSharp;

namespace ComMP.UnitTests;

public sealed class ContentDomainTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 9, 0, 0, TimeSpan.Zero);

    private static ContentFields Quote(params Channel[] channels) => new(ContentKind.DailyQuote, null, "Günün sözü", "Bağlam", "tr", "felsefe",
        "Merak eden öğrenir.", "Ada Demir (kurgusal)", "ComMP demo", LicenceBasis.OwnWork, null, null, null, null,
        channels.Length == 0 ? [Channel.App] : channels, null, null);

    [Fact]
    public void Daily_quote_needs_author_and_source()
    {
        Assert.Throws<DomainException>(() => new ContentItem(Guid.Empty, Guid.NewGuid(), Quote() with { SourceCredit = null }, null, Now));
        Assert.Throws<DomainException>(() => new ContentItem(Guid.Empty, Guid.NewGuid(), Quote() with { QuoteAuthor = " " }, null, Now));
    }

    [Theory]
    [InlineData("https://example.test/a", true)]
    [InlineData("/events", true)]
    [InlineData("//evil.test", false)]
    [InlineData("http://example.test", false)]
    [InlineData("javascript:alert(1)", false)]
    public void Call_to_action_links_must_be_https_or_relative(string url, bool ok)
    {
        var fields = Quote() with { CtaLabel = "Git", CtaUrl = url };
        if (ok)
        {
            Assert.Equal(url, new ContentItem(Guid.Empty, Guid.NewGuid(), fields, null, Now).CtaUrl);
        }
        else
        {
            Assert.Throws<DomainException>(() => new ContentItem(Guid.Empty, Guid.NewGuid(), fields, null, Now));
        }
    }

    [Fact]
    public void Live_only_when_published_inside_the_window_and_on_that_channel()
    {
        var item = new ContentItem(Guid.Empty, Guid.NewGuid(), Quote(Channel.App) with { PublishFromUtc = Now.AddHours(1) }, null, Now);
        Assert.False(item.IsLiveOn(Channel.App, Now));
        item.Publish(null, Now);
        Assert.False(item.IsLiveOn(Channel.App, Now));
        Assert.True(item.IsLiveOn(Channel.App, Now.AddHours(2)));
        Assert.False(item.IsLiveOn(Channel.Website, Now.AddHours(2)));
        item.Archive(Now);
        Assert.False(item.IsLiveOn(Channel.App, Now.AddHours(2)));
        Assert.Throws<DomainException>(() => item.Publish(null, Now));
    }

    [Fact]
    public void Media_rights_need_evidence_for_permissions_and_limit_channels()
    {
        Assert.Throws<DomainException>(() => new MediaRights("Foto", LicenceBasis.WrittenPermission, null, [Channel.App], null, null) is var r
            ? new MediaAsset(Guid.Empty, Guid.NewGuid(), "k", "image/jpeg", 10, 10, 1, "alt", r, null, Now) : null);
        var asset = new MediaAsset(Guid.Empty, Guid.NewGuid(), "k", "image/jpeg", 10, 10, 1, "alt",
            new MediaRights("Foto", LicenceBasis.WrittenPermission, null, [Channel.App, Channel.Facebook], new DateOnly(2027, 1, 1), "IZIN-1"), null, Now);
        Assert.Null(asset.RightsProblem(Channel.Facebook, new DateOnly(2026, 12, 12)));
        Assert.NotNull(asset.RightsProblem(Channel.Instagram, new DateOnly(2026, 12, 12)));
        Assert.NotNull(asset.RightsProblem(Channel.App, new DateOnly(2027, 1, 2)));
    }

    [Fact]
    public void Captions_adapt_per_channel_without_new_wording()
    {
        var item = new ContentItem(Guid.Empty, Guid.NewGuid(), Quote(Channel.Instagram, Channel.Facebook, Channel.WhatsApp), null, Now);
        var insta = CaptionComposer.Caption(item, Channel.Instagram, "https://site.test/c/1", null);
        var fb = CaptionComposer.Caption(item, Channel.Facebook, "https://site.test/c/1", null);
        var wa = CaptionComposer.Caption(item, Channel.WhatsApp, "https://site.test/c/1", null);
        foreach (var caption in new[] { insta, fb, wa })
        {
            Assert.Contains("Merak eden öğrenir.", caption, StringComparison.Ordinal);
            Assert.Contains("Ada Demir (kurgusal)", caption, StringComparison.Ordinal);
        }

        Assert.DoesNotContain("https://", insta, StringComparison.Ordinal);
        Assert.Contains("https://site.test/c/1", fb, StringComparison.Ordinal);
        Assert.StartsWith("*Günün sözü*", wa, StringComparison.Ordinal);
        Assert.Equal("#aktiffelsefe #gea #felsefe", CaptionComposer.Hashtags(item, Channel.Instagram, ["Aktiffelsefe"], ["GEA"]));
        Assert.Null(CaptionComposer.Hashtags(item, Channel.WhatsApp, ["Aktiffelsefe"], []));
    }

    [Fact]
    public void Image_processor_accepts_by_signature_and_drops_metadata()
    {
        var processor = new SkiaImageProcessor();
        Assert.Null(SkiaImageProcessor.Sniff("GIF89a"u8));
        Assert.Equal("image/png", SkiaImageProcessor.Sniff(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0 }));
        Assert.Throws<DomainException>(() => processor.Process("not an image at all"u8));

        using var bitmap = new SKBitmap(3000, 1000);
        using (var canvas = new SKCanvas(bitmap))
        {
            canvas.Clear(SKColors.OrangeRed);
        }

        var jpeg = SkiaImageProcessor.Encode(bitmap);
        var payload = Encoding.ASCII.GetBytes("Exif\0\0MM\0*\0\0\0\b\0\0\0\0\0\0GPS-SECRET");
        var app1 = new byte[] { 0xFF, 0xE1, 0, (byte)(payload.Length + 2) }.Concat(payload);
        var withExif = jpeg[..2].Concat(app1).Concat(jpeg[2..]).ToArray();

        var result = processor.Process(withExif);
        Assert.Equal((2048, 683), (result.Width, result.Height)); // long edge capped
        Assert.DoesNotContain("GPS-SECRET", Encoding.ASCII.GetString(result.PublicJpeg), StringComparison.Ordinal);
        using var square = SKBitmap.Decode(processor.Crop(result.PublicJpeg, AspectRatio.Square));
        Assert.Equal((1080, 1080), (square.Width, square.Height));
    }
}
