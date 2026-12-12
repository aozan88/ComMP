using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using ComMP.Application.Content;
using ComMP.Infrastructure.Media;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;

namespace ComMP.IntegrationTests;

/// <summary>
/// Slice F gate (ROADMAP Milestone 5): one canonical item reaches the app and the website, editors
/// prepare Instagram/Facebook/WhatsApp material without rewriting, image rights are enforced, uploads
/// lose their metadata, and a relationship alone never allows editing (MVP_SCOPE §7 step 5).
/// </summary>
public sealed class ContentTests(AfApi api) : IClassFixture<AfApi>
{
    private const string Zeynep = "zeynep@af.example.test"; // Editor (organization)
    private const string Ayse = "ayse@af.example.test";     // Member + GEA Volunteer, no Editor role
    private const string Mehmet = "mehmet@af.example.test"; // BranchAdmin: no content permissions

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    internal static byte[] TestJpeg(int w = 640, int h = 480, string? exifNote = null)
    {
        using var bitmap = new SKBitmap(w, h);
        using (var canvas = new SKCanvas(bitmap))
        {
            canvas.Clear(SKColors.SteelBlue);
        }

        var jpeg = SkiaImageProcessor.Encode(bitmap);
        if (exifNote is null)
        {
            return jpeg;
        }

        // A minimal EXIF (APP1) block right after the JPEG start marker, carrying a fake GPS note.
        var tiff = new byte[] { (byte)'M', (byte)'M', 0, 42, 0, 0, 0, 8, 0, 0, 0, 0, 0, 0 };
        var payload = Encoding.ASCII.GetBytes("Exif\0\0").Concat(tiff).Concat(Encoding.ASCII.GetBytes(exifNote)).ToArray();
        var length = payload.Length + 2;
        var app1 = new byte[] { 0xFF, 0xE1, (byte)(length >> 8), (byte)(length & 0xFF) }.Concat(payload).ToArray();
        return jpeg[..2].Concat(app1).Concat(jpeg[2..]).ToArray();
    }

    internal static async Task<HttpResponseMessage> UploadAsync(HttpClient client, byte[] bytes, string channels, string fileName = "photo.jpg")
    {
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        form.Add(file, "file", fileName);
        form.Add(new StringContent("Test görseli"), "altText");
        form.Add(new StringContent("Test suite"), "creator");
        form.Add(new StringContent("OwnWork"), "licence");
        form.Add(new StringContent(channels), "allowedChannels");
        return await client.PostAsync("/api/manage/media", form, Ct);
    }

    private async Task<MediaAssetDto> UploadOkAsync(HttpClient client, string channels, byte[]? bytes = null)
    {
        var r = await UploadAsync(client, bytes ?? TestJpeg(), channels);
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var asset = (await r.Content.ReadFromJsonAsync<MediaAssetDto>(Ct))!;
        api.TrackMedia(asset.Id);
        return asset;
    }

    private static SaveContentRequest Article(string title, Guid? image, params string[] channels) =>
        new("Article", null, title, "Test gövdesi", "tr", "test", null, null, null, "OwnWork", null, null, null, image, channels, null, null);

    private async Task<ContentDetailDto> CreateAsync(HttpClient client, SaveContentRequest body)
    {
        var r = await client.PostAsJsonAsync("/api/manage/content", body, Ct);
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var item = (await r.Content.ReadFromJsonAsync<ContentDetailDto>(Ct))!;
        api.TrackContent(item.Id);
        return item;
    }

    [Fact]
    public async Task Public_feed_shows_only_published_items_with_their_branding()
    {
        using var guest = api.Anonymous();
        var web = (await guest.GetFromJsonAsync<List<PublicContentDto>>("/api/content/feed?channel=Website", Ct))!;
        var quote = Assert.Single(web, c => c.Id == api.SeedId("content", "gunun-sozu"));
        Assert.Equal("aktiffelsefe", quote.Unit.Key);
        Assert.NotNull(quote.Image);
        Assert.DoesNotContain(web, c => c.Id == api.SeedId("content", "gea-egitim")); // draft
        var app = (await guest.GetFromJsonAsync<List<PublicContentDto>>("/api/content/feed?channel=App&kind=Prompt", Ct))!;
        Assert.Contains(app, c => c.Id == api.SeedId("content", "nefes"));
        Assert.All(app, c => Assert.Equal("Prompt", c.Kind));
        Assert.Equal(HttpStatusCode.BadRequest, (await guest.GetAsync("/api/content/feed?channel=WhatsApp", Ct)).StatusCode);

        // Media of a live item is public; media used only by a draft is not.
        var img = await guest.GetAsync(quote.Image!.Url, Ct);
        Assert.Equal(HttpStatusCode.OK, img.StatusCode);
        Assert.Equal("image/jpeg", img.Content.Headers.ContentType!.MediaType);
        Assert.Equal(HttpStatusCode.NotFound, (await guest.GetAsync($"/api/media/{api.SeedId("media", "gea-gorsel")}/public", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await guest.GetAsync($"/api/content/{api.SeedId("content", "gea-egitim")}", Ct)).StatusCode);
        var units = (await guest.GetFromJsonAsync<List<PublishingUnitDto>>("/api/content/units", Ct))!;
        Assert.Contains(units, u => u.Key == "gea" && u.Name == "GEA Arama Kurtarma");
    }

    [Fact]
    public async Task Seeding_restores_missing_demo_image_files()
    {
        // A fresh clone (or a cleaned .data folder) against an already seeded database.
        var storage = api.Factory.Services.GetRequiredService<IObjectStorage>();
        await storage.DeleteAsync("media/public/seed-af-nefes-gorsel-public.jpg", Ct);
        await TestProducts.SeedAsync(api.Factory, api.Product);
        using var guest = api.Anonymous();
        Assert.Equal(HttpStatusCode.OK, (await guest.GetAsync($"/api/media/{api.SeedId("media", "nefes-gorsel")}/public", Ct)).StatusCode);
    }

    [Fact]
    public async Task A_relationship_alone_cannot_edit_content_an_editor_can()
    {
        foreach (var email in new[] { Ayse, Mehmet })
        {
            using var c = await api.SignInAsync(email);
            Assert.Equal(HttpStatusCode.Forbidden, (await c.PostAsJsonAsync("/api/manage/content", Article("Yetkisiz", null, "App"), Ct)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync("/api/manage/content", Ct)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await UploadAsync(c, TestJpeg(), "App")).StatusCode);
        }

        using var editor = await api.SignInAsync(Zeynep);
        var gea = Article("GEA duyurusu", null, "App", "Website") with { SubOrganizationId = api.SeedId("suborg", "gea") };
        var item = await CreateAsync(editor, gea);
        Assert.Equal("Draft", item.Status);
        Assert.Equal("gea", item.Unit.Key);
        Assert.True(item.Capabilities.CanEdit && item.Capabilities.CanPublish);

        using var member = await api.SignInAsync(Ayse);
        Assert.Equal(HttpStatusCode.Forbidden, (await member.PostAsync($"/api/manage/content/{item.Id}/publish", null, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await member.GetAsync($"/api/manage/content/{item.Id}", Ct)).StatusCode);
    }

    [Fact]
    public async Task Uploads_are_checked_by_signature_and_lose_their_metadata()
    {
        using var editor = await api.SignInAsync(Zeynep);
        var notAnImage = Encoding.UTF8.GetBytes("<svg xmlns='http://www.w3.org/2000/svg'/> pretending to be a jpeg");
        Assert.Equal(HttpStatusCode.BadRequest, (await UploadAsync(editor, notAnImage, "App")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await UploadAsync(editor, TestJpeg(100, 100), "App")).StatusCode); // too small
        Assert.Equal(HttpStatusCode.BadRequest, (await UploadAsync(editor, TestJpeg(), "")).StatusCode); // no channel

        var original = TestJpeg(exifNote: "GPS 39.7767N 30.5206E");
        Assert.Contains("GPS 39.7767N", Encoding.ASCII.GetString(original), StringComparison.Ordinal);
        var asset = await UploadOkAsync(editor, "App,Website", original);
        Assert.Equal((640, 480), (asset.Width, asset.Height));

        var stored = await editor.GetByteArrayAsync(asset.Url, Ct);
        var text = Encoding.ASCII.GetString(stored);
        Assert.DoesNotContain("Exif", text, StringComparison.Ordinal);
        Assert.DoesNotContain("GPS 39.7767N", text, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.NotFound, (await editor.GetAsync($"/api/media/{asset.Id}/original", Ct)).StatusCode);
        using var guest = api.Anonymous();
        Assert.Equal(HttpStatusCode.NotFound, (await guest.GetAsync(asset.Url, Ct)).StatusCode); // not used by a live item yet
    }

    [Fact]
    public async Task Publishing_follows_image_rights_and_reaches_app_and_website()
    {
        using var editor = await api.SignInAsync(Zeynep);
        var appOnly = await UploadOkAsync(editor, "App");
        var item = await CreateAsync(editor, Article("Hakları sınırlı görsel", appOnly.Id, "App", "Website"));

        var refused = await editor.PostAsync($"/api/manage/content/{item.Id}/publish", null, Ct);
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Contains("Website", await refused.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);

        var rights = new SaveMediaRightsRequest("Test görseli", "Test suite", "OwnWork", null, ["App", "Website"], null, null);
        Assert.Equal(HttpStatusCode.OK, (await editor.PutAsJsonAsync($"/api/manage/media/{appOnly.Id}/rights", rights, Ct)).StatusCode);
        var published = (await (await editor.PostAsync($"/api/manage/content/{item.Id}/publish", null, Ct)).Content.ReadFromJsonAsync<ContentDetailDto>(Ct))!;
        Assert.Equal("Published", published.Status);
        Assert.Equal(["App", "Website"], published.History.Select(h => h.Channel).Order().ToList());
        Assert.All(published.History, h => Assert.Equal("Native", h.Method));

        using var guest = api.Anonymous();
        Assert.Contains((await guest.GetFromJsonAsync<List<PublicContentDto>>("/api/content/feed?channel=App", Ct))!, c => c.Id == item.Id);
        Assert.Equal(HttpStatusCode.OK, (await guest.GetAsync($"/api/content/{item.Id}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await guest.GetAsync(appOnly.Url, Ct)).StatusCode); // now public

        // Expired rights block publishing too.
        var expired = rights with { ReviewOn = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-2) };
        Assert.Equal(HttpStatusCode.OK, (await editor.PutAsJsonAsync($"/api/manage/media/{appOnly.Id}/rights", expired, Ct)).StatusCode);
        var again = await CreateAsync(editor, Article("Süresi dolmuş hak", appOnly.Id, "App"));
        Assert.Equal(HttpStatusCode.BadRequest, (await editor.PostAsync($"/api/manage/content/{again.Id}/publish", null, Ct)).StatusCode);
    }

    [Fact]
    public async Task Editor_prepares_channel_variants_and_a_manual_package_without_rewriting()
    {
        using var editor = await api.SignInAsync(Zeynep);
        var body = new SaveContentRequest("DailyQuote", null, "Test sözü", "Bağlam metni.", "tr", "felsefe", "Merak, bilgeliğin başlangıcıdır.",
            "Ada Demir (kurgusal)", "ComMP test metni", "OwnWork", "Seminere katıl", "https://example.test/seminer", null,
            api.SeedId("media", "ada-portre"), ["App", "Website", "Instagram", "Facebook", "WhatsApp"], null, null);
        var item = await CreateAsync(editor, body);

        var prepared = (await (await editor.PostAsync($"/api/manage/content/{item.Id}/variants/prepare", null, Ct)).Content
            .ReadFromJsonAsync<ContentDetailDto>(Ct))!;
        Assert.Equal(["Facebook", "Instagram", "WhatsApp"], prepared.Variants.Select(v => v.Channel).Order().ToList());
        var insta = prepared.Variants.Single(v => v.Channel == "Instagram");
        Assert.Contains("“Merak, bilgeliğin başlangıcıdır.”", insta.Caption, StringComparison.Ordinal);
        Assert.Contains("Bağlantı profilde", insta.Caption, StringComparison.Ordinal);
        Assert.DoesNotContain("https://", insta.Caption, StringComparison.Ordinal);
        Assert.Equal("Portrait", insta.Aspect);
        Assert.Contains("#aktiffelsefe", insta.Hashtags!, StringComparison.Ordinal);
        Assert.Contains("https://example.test/seminer", prepared.Variants.Single(v => v.Channel == "Facebook").Caption, StringComparison.Ordinal);
        Assert.Null(prepared.Variants.Single(v => v.Channel == "WhatsApp").Hashtags);

        // A hand edit survives regeneration.
        var edit = new SaveVariantRequest("Elle yazılmış açıklama", "#elle", "Square");
        Assert.Equal(HttpStatusCode.OK, (await editor.PutAsJsonAsync($"/api/manage/content/{item.Id}/variants/Instagram", edit, Ct)).StatusCode);
        var again = (await (await editor.PostAsync($"/api/manage/content/{item.Id}/variants/prepare", null, Ct)).Content
            .ReadFromJsonAsync<ContentDetailDto>(Ct))!;
        var kept = again.Variants.Single(v => v.Channel == "Instagram");
        Assert.Equal(("Elle yazılmış açıklama", "Square", true), (kept.Caption, kept.Aspect, kept.EditedByHand));

        // The package holds the caption, the cropped image and the steps.
        var zipResponse = await editor.GetAsync($"/api/manage/content/{item.Id}/variants/Facebook/package", Ct);
        Assert.Equal(HttpStatusCode.OK, zipResponse.StatusCode);
        Assert.Equal("application/zip", zipResponse.Content.Headers.ContentType!.MediaType);
        using (var zip = new ZipArchive(await zipResponse.Content.ReadAsStreamAsync(Ct)))
        {
            Assert.Equal(["README.txt", "caption.txt", "image-landscape.jpg"], zip.Entries.Select(e => e.FullName).Order(StringComparer.Ordinal).ToList());
            await using var image = await zip.GetEntry("image-landscape.jpg")!.OpenAsync(Ct);
            using var bitmap = SKBitmap.Decode(image);
            Assert.Equal((1200, 630), (bitmap.Width, bitmap.Height));
        }

        // Marking a channel as posted needs a published item and an https link.
        Assert.Equal(HttpStatusCode.Conflict,
            (await editor.PostAsJsonAsync($"/api/manage/content/{item.Id}/variants/Instagram/published", new MarkPublishedRequest(null), Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await editor.PostAsync($"/api/manage/content/{item.Id}/publish", null, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await editor.PostAsJsonAsync($"/api/manage/content/{item.Id}/variants/Instagram/published",
            new MarkPublishedRequest("http://insecure.example.test/p/1"), Ct)).StatusCode);
        var posted = (await (await editor.PostAsJsonAsync($"/api/manage/content/{item.Id}/variants/Instagram/published",
            new MarkPublishedRequest("https://www.instagram.com/p/demo"), Ct)).Content.ReadFromJsonAsync<ContentDetailDto>(Ct))!;
        var manual = Assert.Single(posted.History, h => h.Method == "Manual");
        Assert.Equal(("Instagram", "https://www.instagram.com/p/demo"), (manual.Channel, manual.ExternalUrl));
    }

    [Fact]
    public async Task Package_is_refused_when_the_image_may_not_go_to_that_channel()
    {
        using var editor = await api.SignInAsync(Zeynep);
        var item = await CreateAsync(editor, Article("WhatsApp denemesi", api.SeedId("media", "seminer-gorsel"), "App", "WhatsApp"));
        var prepared = (await (await editor.PostAsync($"/api/manage/content/{item.Id}/variants/prepare", null, Ct)).Content
            .ReadFromJsonAsync<ContentDetailDto>(Ct))!;
        Assert.NotNull(Assert.Single(prepared.Variants).RightsProblem);
        Assert.Equal(HttpStatusCode.BadRequest, (await editor.GetAsync($"/api/manage/content/{item.Id}/variants/WhatsApp/package", Ct)).StatusCode);
    }

    [Fact]
    public async Task Daily_quote_needs_attribution_and_source()
    {
        using var editor = await api.SignInAsync(Zeynep);
        var missingSource = new SaveContentRequest("DailyQuote", null, "Kaynaksız söz", null, "tr", null, "Bir söz", "Biri", null, "OwnWork",
            null, null, null, null, ["App"], null, null);
        Assert.Equal(HttpStatusCode.BadRequest, (await editor.PostAsJsonAsync("/api/manage/content", missingSource, Ct)).StatusCode);
        var badLink = Article("Kötü bağlantı", null, "App") with { CtaLabel = "Tıkla", CtaUrl = "javascript:alert(1)" };
        Assert.Equal(HttpStatusCode.BadRequest, (await editor.PostAsJsonAsync("/api/manage/content", badLink, Ct)).StatusCode);
    }
}

public sealed class BudoxContentTests(BudoxApi api) : IClassFixture<BudoxApi>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Budox_feed_is_its_own_and_german()
    {
        using var guest = api.Anonymous();
        var feed = (await guest.GetFromJsonAsync<List<PublicContentDto>>("/api/content/feed?channel=App", Ct))!;
        Assert.NotEmpty(feed);
        Assert.All(feed, c => Assert.Equal(("budox", "de"), (c.Unit.Key, c.Language)));
        var afItem = DemoSeederIds.Af("content", "gunun-sozu");
        Assert.Equal(HttpStatusCode.NotFound, (await guest.GetAsync($"/api/content/{afItem}", Ct)).StatusCode);

        using var admin = await api.SignInAsync("anna@budox.example.test");
        var promo = (await admin.GetFromJsonAsync<ContentDetailDto>($"/api/manage/content/{api.SeedId("content", "fight-night-promo")}", Ct))!;
        Assert.Equal("Fight Night", promo.EventTitle);
        using var member = await api.SignInAsync("mert@budox.example.test");
        Assert.Equal(HttpStatusCode.Forbidden, (await member.GetAsync("/api/manage/content", Ct)).StatusCode);
    }
}

internal static class DemoSeederIds
{
    public static Guid Af(string kind, string key) => ComMP.Infrastructure.Seeding.DemoSeeder.Id("af", kind, key);
}
