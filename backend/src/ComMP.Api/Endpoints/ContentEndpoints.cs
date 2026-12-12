using ComMP.Application.Content;
using Microsoft.AspNetCore.Http.HttpResults;

namespace ComMP.Api.Endpoints;

internal static class ContentEndpoints
{
    public static IEndpointRouteBuilder MapContentEndpoints(this IEndpointRouteBuilder app)
    {
        // Public side (no sign-in): the app feed and the website read the same canonical items.
        var pub = app.MapGroup("/api/content").WithTags("Content");
        pub.MapGet("/units", async (ContentService s, CancellationToken ct) => TypedResults.Ok(await s.UnitsAsync(ct).ConfigureAwait(false)))
            .WithName("ListPublishingUnits").WithSummary("Publishing units (organization and sub-organizations) with their branding (D-17).");
        pub.MapGet("/feed", async (string? channel, string? kind, int? take, ContentService s, CancellationToken ct) =>
                TypedResults.Ok(await s.FeedAsync(channel ?? "App", kind, take ?? 20, ct).ConfigureAwait(false)))
            .WithName("ContentFeed").WithSummary("Published items for the app (channel=App) or the website (channel=Website). Newest first.");
        pub.MapGet("/{contentId:guid}", async (Guid contentId, ContentService s, CancellationToken ct) =>
                TypedResults.Ok(await s.PublicAsync(contentId, ct).ConfigureAwait(false)))
            .WithName("GetPublicContent").WithSummary("One published item (public website page).").ProducesProblem(StatusCodes.Status404NotFound);

        app.MapGet("/api/media/{assetId:guid}/{rendition}", async (Guid assetId, string rendition, MediaService s, HttpContext http, CancellationToken ct) =>
            {
                var bytes = await s.RenditionAsync(assetId, rendition, ct).ConfigureAwait(false);
                http.Response.Headers.CacheControl = "private, max-age=300";
                return TypedResults.File(bytes, "image/jpeg");
            })
            .WithTags("Content").WithName("GetMedia").Produces(StatusCodes.Status200OK, contentType: "image/jpeg")
            .WithSummary("A metadata-free rendition (public, square, portrait, landscape). Public only for live items; otherwise Content.Edit.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        // Editor side.
        var m = app.MapGroup("/api/manage").WithTags("Content").RequireAuthorization();
        m.MapGet("/content", async (ContentService s, CancellationToken ct) => TypedResults.Ok(await s.ManageListAsync(ct).ConfigureAwait(false)))
            .WithName("ListManagedContent").ProducesProblem(StatusCodes.Status403Forbidden);
        m.MapPost("/content", async (SaveContentRequest body, ContentService s, CancellationToken ct) =>
                TypedResults.Ok(await s.CreateAsync(body, ct).ConfigureAwait(false)))
            .WithName("CreateContent").WithSummary("Create a canonical item (draft). Needs Content.Edit for its publishing unit.")
            .ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status403Forbidden);
        m.MapGet("/content/{contentId:guid}", async (Guid contentId, ContentService s, CancellationToken ct) =>
                TypedResults.Ok(await s.GetAsync(contentId, ct).ConfigureAwait(false)))
            .WithName("GetManagedContent").ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status404NotFound);
        m.MapPut("/content/{contentId:guid}", async (Guid contentId, SaveContentRequest body, ContentService s, CancellationToken ct) =>
                TypedResults.Ok(await s.UpdateAsync(contentId, body, ct).ConfigureAwait(false)))
            .WithName("UpdateContent").ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status403Forbidden);
        m.MapPost("/content/{contentId:guid}/publish", async (Guid contentId, ContentService s, CancellationToken ct) =>
                TypedResults.Ok(await s.PublishAsync(contentId, ct).ConfigureAwait(false)))
            .WithName("PublishContent").WithSummary("Publish to the app and website. Refused (400 rights) when the image rights do not allow a channel.")
            .ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status403Forbidden);
        m.MapPost("/content/{contentId:guid}/archive", async (Guid contentId, ContentService s, CancellationToken ct) =>
                TypedResults.Ok(await s.ArchiveAsync(contentId, ct).ConfigureAwait(false)))
            .WithName("ArchiveContent").ProducesProblem(StatusCodes.Status403Forbidden);
        m.MapPost("/content/{contentId:guid}/variants/prepare", async (Guid contentId, ContentService s, CancellationToken ct) =>
                TypedResults.Ok(await s.PrepareVariantsAsync(contentId, ct).ConfigureAwait(false)))
            .WithName("PrepareVariants").WithSummary("Create or refresh the Instagram/Facebook/WhatsApp variants from the canonical item. Hand edits are kept.");
        m.MapPut("/content/{contentId:guid}/variants/{channel}", async (Guid contentId, string channel, SaveVariantRequest body, ContentService s,
                    CancellationToken ct) => TypedResults.Ok(await s.SaveVariantAsync(contentId, channel, body, ct).ConfigureAwait(false)))
            .WithName("SaveVariant").ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status404NotFound);
        m.MapGet("/content/{contentId:guid}/variants/{channel}/package", async Task<FileContentHttpResult> (Guid contentId, string channel, ContentService s,
                    CancellationToken ct) =>
                {
                    var (name, zip) = await s.PackageAsync(contentId, channel, ct).ConfigureAwait(false);
                    return TypedResults.File(zip, "application/zip", name);
                })
            .WithName("DownloadPublishPackage").Produces(StatusCodes.Status200OK, contentType: "application/zip").WithSummary("Manual publishing package: caption, cropped image and posting steps (zip).")
            .ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status404NotFound);
        m.MapPost("/content/{contentId:guid}/variants/{channel}/published", async (Guid contentId, string channel, MarkPublishedRequest body,
                    ContentService s, CancellationToken ct) => TypedResults.Ok(await s.MarkPublishedAsync(contentId, channel, body, ct).ConfigureAwait(false)))
            .WithName("MarkVariantPublished").WithSummary("Record that the item was posted by hand on this channel.")
            .ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status409Conflict);

        m.MapGet("/media", async (MediaService s, CancellationToken ct) => TypedResults.Ok(await s.ListAsync(ct).ConfigureAwait(false)))
            .WithName("ListMedia").ProducesProblem(StatusCodes.Status403Forbidden);
        m.MapPost("/media", async (HttpRequest request, MediaService s, CancellationToken ct) =>
                {
                    var form = await request.ReadFormAsync(ct).ConfigureAwait(false);
                    var file = form.Files.GetFile("file") ?? throw new Domain.Common.DomainException("validation", "Choose an image file.");
                    if (file.Length > MediaService.MaxUploadBytes)
                    {
                        throw new Domain.Common.DomainException("validation", "The image is larger than 8 MB.");
                    }

                    using var buffer = new MemoryStream();
                    await file.CopyToAsync(buffer, ct).ConfigureAwait(false);
                    var rights = new SaveMediaRightsRequest(form["altText"].ToString(), form["creator"].ToString(), form["licence"].ToString(),
                        Optional(form["licenceDetail"]), form["allowedChannels"].ToString().Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
                        DateOnly.TryParse(form["reviewOn"].ToString(), System.Globalization.CultureInfo.InvariantCulture, out var review) ? review : null,
                        Optional(form["evidenceReference"]));
                    return TypedResults.Ok(await s.UploadAsync(buffer.ToArray(), rights, ct).ConfigureAwait(false));
                })
            .DisableAntiforgery() // bearer-token API: no cookies are read here
            .WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(MediaService.MaxUploadBytes + (64 * 1024)))
            .Accepts<IFormFile>("multipart/form-data").Produces<MediaAssetDto>()
            .WithName("UploadMedia")
            .WithSummary("multipart/form-data: file, altText, creator, licence, licenceDetail, allowedChannels (comma-separated), reviewOn, evidenceReference.")
            .ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status403Forbidden);
        m.MapPut("/media/{assetId:guid}/rights", async (Guid assetId, SaveMediaRightsRequest body, MediaService s, CancellationToken ct) =>
                TypedResults.Ok(await s.UpdateRightsAsync(assetId, body, ct).ConfigureAwait(false)))
            .WithName("UpdateMediaRights").ProducesProblem(StatusCodes.Status400BadRequest);

        return app;
    }

    private static string? Optional(Microsoft.Extensions.Primitives.StringValues v) => string.IsNullOrWhiteSpace(v.ToString()) ? null : v.ToString();
}
