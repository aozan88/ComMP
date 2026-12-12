using System.Security.Cryptography;
using ComMP.Application.Audit;
using ComMP.Application.Common;
using ComMP.Application.IdentityAccess;
using ComMP.Application.Organization;
using ComMP.Domain.Common;
using ComMP.Domain.Content;
using ComMP.Domain.IdentityAccess;
using Microsoft.EntityFrameworkCore;

namespace ComMP.Application.Content;

/// <summary>
/// Media library (D-11, D-26). Uploads are checked by signature, capped in size and pixels, and
/// re-encoded; only the metadata-free public rendition and its crops are ever served.
/// </summary>
public sealed class MediaService(
    IAppDbContext db,
    ICurrentUser user,
    AccessService access,
    OrganizationContext org,
    AuditLog audit,
    IObjectStorage storage,
    IImageProcessor images)
{
    public const long MaxUploadBytes = 8 * 1024 * 1024;

    public static readonly IReadOnlyList<string> Renditions = ["public", "square", "portrait", "landscape"];

    public static string UrlOf(Guid assetId, string rendition = "public") => $"/api/media/{assetId}/{rendition}";

    public async Task<IReadOnlyList<MediaAssetDto>> ListAsync(CancellationToken ct)
    {
        await access.RequireAnywhereAsync(Permissions.ContentEdit, ct).ConfigureAwait(false);
        var assets = await db.MediaAssets.AsNoTracking().OrderByDescending(a => a.UploadedAtUtc).Take(200).ToListAsync(ct).ConfigureAwait(false);
        return assets.Select(ToDto).ToList();
    }

    public async Task<MediaAssetDto> UploadAsync(byte[] upload, SaveMediaRightsRequest rights, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(upload);
        ArgumentNullException.ThrowIfNull(rights);
        await access.RequireAnywhereAsync(Permissions.ContentEdit, ct).ConfigureAwait(false);
        if (upload.Length == 0 || upload.Length > MaxUploadBytes)
        {
            throw new DomainException("validation", $"The image must be between 1 byte and {MaxUploadBytes / 1024 / 1024} MB.");
        }

        var processed = images.Process(upload);
        var key = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16));
        var asset = new MediaAsset(Guid.Empty, await org.OrganizationIdAsync(ct).ConfigureAwait(false), key, "image/jpeg", processed.Width, processed.Height,
            processed.PublicJpeg.Length, rights.AltText, Rights(rights), user.PersonId, access.Now);

        // The original stays private (never served); the public rendition has no metadata.
        await storage.PutAsync(OriginalKey(key), upload, processed.OriginalContentType, ct).ConfigureAwait(false);
        await storage.PutAsync(PublicKey(key, "public"), processed.PublicJpeg, "image/jpeg", ct).ConfigureAwait(false);
        db.MediaAssets.Add(asset);
        await audit.RecordAsync("media.uploaded", "MediaAsset", asset.Id, $"{processed.Width}x{processed.Height}, {asset.Licence}", ct).ConfigureAwait(false);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return ToDto(asset);
    }

    public async Task<MediaAssetDto> UpdateRightsAsync(Guid assetId, SaveMediaRightsRequest rights, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(rights);
        await access.RequireAnywhereAsync(Permissions.ContentEdit, ct).ConfigureAwait(false);
        var asset = await db.MediaAssets.FirstOrDefaultAsync(a => a.Id == assetId, ct).ConfigureAwait(false) ?? throw new NotFoundException("Media");
        asset.SetRights(Rights(rights));
        await audit.RecordAsync("media.rights.changed", "MediaAsset", asset.Id, $"{asset.Licence}; {string.Join(',', asset.AllowedChannels)}", ct)
            .ConfigureAwait(false);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return ToDto(asset);
    }

    /// <summary>
    /// A public rendition or crop. Anyone may fetch media of an item that is live on the app or website;
    /// anything else needs Content.Edit. Originals are never served.
    /// </summary>
    public async Task<byte[]> RenditionAsync(Guid assetId, string rendition, CancellationToken ct)
    {
        if (!Renditions.Contains(rendition))
        {
            throw new NotFoundException("Media");
        }

        var asset = await db.MediaAssets.AsNoTracking().FirstOrDefaultAsync(a => a.Id == assetId, ct).ConfigureAwait(false)
            ?? throw new NotFoundException("Media");
        var now = access.Now;
        var items = await db.ContentItems.AsNoTracking().Where(c => c.ImageAssetId == assetId && c.Status == ContentStatus.Published)
            .ToListAsync(ct).ConfigureAwait(false);
        var isPublic = items.Any(c => c.IsLiveOn(Channel.App, now) || c.IsLiveOn(Channel.Website, now));
        if (!isPublic)
        {
            if (!user.IsAuthenticated)
            {
                throw new NotFoundException("Media");
            }

            await access.RequireAnywhereAsync(Permissions.ContentEdit, ct).ConfigureAwait(false);
        }

        return await BytesAsync(asset, rendition, ct).ConfigureAwait(false);
    }

    internal async Task<byte[]> BytesAsync(MediaAsset asset, string rendition, CancellationToken ct)
    {
        var key = PublicKey(asset.StorageKey, rendition);
        if (await storage.GetAsync(key, ct).ConfigureAwait(false) is { } cached)
        {
            return cached;
        }

        var source = await storage.GetAsync(PublicKey(asset.StorageKey, "public"), ct).ConfigureAwait(false)
            ?? throw new NotFoundException("Media file");
        var crop = images.Crop(source, Enum.Parse<AspectRatio>(rendition, ignoreCase: true));
        await storage.PutAsync(key, crop, "image/jpeg", ct).ConfigureAwait(false);
        return crop;
    }

    internal static MediaAssetDto ToDto(MediaAsset a) => new(a.Id, a.AltText, a.Width, a.Height, a.Creator, a.Licence.ToString(), a.LicenceDetail,
        a.AllowedChannels.Select(c => c.ToString()).ToList(), a.ReviewOn, a.EvidenceReference, a.UploadedAtUtc, UrlOf(a.Id));

    internal static MediaRights Rights(SaveMediaRightsRequest r) => new(r.Creator, ParseEnum<LicenceBasis>(r.Licence, "licence"), r.LicenceDetail,
        r.AllowedChannels.Select(c => ParseEnum<Channel>(c, "channel")).ToList(), r.ReviewOn, r.EvidenceReference);

    internal static T ParseEnum<T>(string value, string name)
        where T : struct, Enum =>
        Enum.TryParse<T>(value, ignoreCase: true, out var v) && Enum.IsDefined(v) ? v : throw new DomainException("validation", $"Unknown {name} \"{value}\".");

    private static string OriginalKey(string key) => $"media/original/{key}";

    private static string PublicKey(string key, string rendition) => $"media/public/{key}-{rendition}.jpg";
}
