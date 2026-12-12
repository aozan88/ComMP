using System.IO.Compression;
using System.Text;
using ComMP.Application.Audit;
using ComMP.Application.Common;
using ComMP.Application.IdentityAccess;
using ComMP.Application.Organization;
using ComMP.Application.Platform;
using ComMP.Domain.Common;
using ComMP.Domain.Content;
using ComMP.Domain.IdentityAccess;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ComMP.Application.Content;

/// <summary>
/// Canonical content, channel variants and the manual publishing package (CONTENT, ARCHITECTURE §8).
/// App and website are native channels; Instagram, Facebook and WhatsApp are prepared here and posted
/// by hand (no WhatsApp Status API). A relationship never grants editing: only Content.Edit does (O-2).
/// </summary>
public sealed class ContentService(
    IAppDbContext db,
    ICurrentUser user,
    AccessService access,
    OrganizationContext org,
    AuditLog audit,
    MediaService media,
    IOptions<ContentOptions> options,
    IOptions<ProductOptions> product)
{
    private static readonly Channel[] Native = [Channel.App, Channel.Website];

    public static AccessScope ScopeOf(ContentItem c) => new(c.OrganizationId, SubOrganizationId: c.SubOrganizationId);

    public async Task<IReadOnlyList<PublishingUnitDto>> UnitsAsync(CancellationToken ct)
    {
        var units = await LoadUnitsAsync(ct).ConfigureAwait(false);
        return [.. units.Values];
    }

    /// <summary>Live items for an owned channel, newest first. No sign-in needed.</summary>
    public async Task<IReadOnlyList<PublicContentDto>> FeedAsync(string channel, string? kind, int take, CancellationToken ct)
    {
        var ch = MediaService.ParseEnum<Channel>(channel, "channel");
        if (!Native.Contains(ch))
        {
            throw new DomainException("validation", "The feed exists for the app and the website only.");
        }

        var now = access.Now;
        var query = db.ContentItems.AsNoTracking().Where(c => c.Status == ContentStatus.Published);
        if (kind is not null)
        {
            var k = MediaService.ParseEnum<ContentKind>(kind, "kind");
            query = query.Where(c => c.Kind == k);
        }

        var items = (await query.OrderByDescending(c => c.PublishFromUtc ?? c.PublishedAtUtc).Take(200).ToListAsync(ct).ConfigureAwait(false))
            .Where(c => c.IsLiveOn(ch, now)).Take(Math.Clamp(take, 1, 50)).ToList();
        return await ToPublicAsync(items, ct).ConfigureAwait(false);
    }

    public async Task<PublicContentDto> PublicAsync(Guid id, CancellationToken ct)
    {
        var item = await db.ContentItems.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct).ConfigureAwait(false);
        var now = access.Now;
        if (item is null || !(item.IsLiveOn(Channel.Website, now) || item.IsLiveOn(Channel.App, now)))
        {
            throw new NotFoundException("Content");
        }

        return (await ToPublicAsync([item], ct).ConfigureAwait(false))[0];
    }

    public async Task<IReadOnlyList<ContentSummaryDto>> ManageListAsync(CancellationToken ct)
    {
        var profile = await access.ProfileAsync(ct).ConfigureAwait(false);
        var now = access.Now;
        if (!profile.HasAnywhere(Permissions.ContentEdit, now))
        {
            throw new ForbiddenException(Permissions.ContentEdit);
        }

        var units = await LoadUnitsAsync(ct).ConfigureAwait(false);
        var items = await db.ContentItems.AsNoTracking().OrderByDescending(c => c.UpdatedAtUtc).Take(500).ToListAsync(ct).ConfigureAwait(false);
        return items.Where(c => profile.Has(Permissions.ContentEdit, ScopeOf(c), now))
            .Select(c => new ContentSummaryDto(c.Id, c.Kind.ToString(), c.Title, c.Status.ToString(), Unit(units, c), Names(c.Channels), c.UpdatedAtUtc,
                c.PublishedAtUtc))
            .ToList();
    }

    public async Task<ContentDetailDto> GetAsync(Guid id, CancellationToken ct)
    {
        var item = await EditableAsync(id, ct).ConfigureAwait(false);
        return await DetailAsync(item, ct).ConfigureAwait(false);
    }

    public async Task<ContentDetailDto> CreateAsync(SaveContentRequest body, CancellationToken ct)
    {
        var fields = await FieldsAsync(body, ct).ConfigureAwait(false);
        var orgId = await org.OrganizationIdAsync(ct).ConfigureAwait(false);
        await access.RequireAsync(Permissions.ContentEdit, new AccessScope(orgId, SubOrganizationId: fields.SubOrganizationId), ct).ConfigureAwait(false);
        var item = new ContentItem(Guid.Empty, orgId, fields, user.PersonId, access.Now);
        db.ContentItems.Add(item);
        await audit.RecordAsync("content.created", "ContentItem", item.Id, $"{item.Kind}: {item.Title}", ct).ConfigureAwait(false);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return await DetailAsync(item, ct).ConfigureAwait(false);
    }

    public async Task<ContentDetailDto> UpdateAsync(Guid id, SaveContentRequest body, CancellationToken ct)
    {
        var item = await EditableAsync(id, ct).ConfigureAwait(false);
        var fields = await FieldsAsync(body, ct).ConfigureAwait(false);
        await access.RequireAsync(Permissions.ContentEdit, new AccessScope(item.OrganizationId, SubOrganizationId: fields.SubOrganizationId), ct)
            .ConfigureAwait(false);
        item.Update(fields, access.Now);
        await audit.RecordAsync("content.updated", "ContentItem", item.Id, item.Title, ct).ConfigureAwait(false);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return await DetailAsync(item, ct).ConfigureAwait(false);
    }

    /// <summary>Publishes to the native channels (app, website). The image's rights must allow each of them (D-26).</summary>
    public async Task<ContentDetailDto> PublishAsync(Guid id, CancellationToken ct)
    {
        var item = await FindAsync(id, ct).ConfigureAwait(false);
        await access.RequireAsync(Permissions.ContentPublish, ScopeOf(item), ct).ConfigureAwait(false);
        var image = await ImageAsync(item, ct).ConfigureAwait(false);
        var today = Today();
        foreach (var ch in item.Channels.Where(Native.Contains))
        {
            if (image?.RightsProblem(ch, today) is { } problem)
            {
                throw new DomainException("rights", problem);
            }
        }

        var first = item.Status != ContentStatus.Published;
        item.Publish(user.PersonId, access.Now);
        if (first)
        {
            foreach (var ch in item.Channels.Where(Native.Contains))
            {
                db.PublicationRecords.Add(new PublicationRecord(Guid.Empty, item.Id, ch, PublicationMethod.Native, user.PersonId, access.Now, null));
            }
        }

        await audit.RecordAsync("content.published", "ContentItem", item.Id, $"{item.Title} → {string.Join(", ", item.Channels.Where(Native.Contains))}", ct)
            .ConfigureAwait(false);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return await DetailAsync(item, ct).ConfigureAwait(false);
    }

    public async Task<ContentDetailDto> ArchiveAsync(Guid id, CancellationToken ct)
    {
        var item = await FindAsync(id, ct).ConfigureAwait(false);
        await access.RequireAsync(Permissions.ContentPublish, ScopeOf(item), ct).ConfigureAwait(false);
        item.Archive(access.Now);
        await audit.RecordAsync("content.archived", "ContentItem", item.Id, item.Title, ct).ConfigureAwait(false);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return await DetailAsync(item, ct).ConfigureAwait(false);
    }

    /// <summary>Creates or refreshes the variant of every external channel the item targets. Hand-edited variants are kept.</summary>
    public async Task<ContentDetailDto> PrepareVariantsAsync(Guid id, CancellationToken ct)
    {
        var item = await EditableAsync(id, ct).ConfigureAwait(false);
        var units = await LoadUnitsAsync(ct).ConfigureAwait(false);
        var promo = await PromoAsync(item, ct).ConfigureAwait(false);
        var existing = await db.ChannelVariants.Where(v => v.ContentItemId == item.Id).ToListAsync(ct).ConfigureAwait(false);
        var brand = Brand(units, item);
        foreach (var ch in item.Channels.Where(c => !Native.Contains(c)))
        {
            var caption = CaptionComposer.Caption(item, ch, PublicUrl(item), promo);
            var tags = CaptionComposer.Hashtags(item, ch, options.Value.DefaultHashtags, brand?.Hashtags ?? []);
            var variant = existing.FirstOrDefault(v => v.Channel == ch);
            if (variant is null)
            {
                db.ChannelVariants.Add(new ChannelVariant(Guid.Empty, item.Id, ch, caption, tags, CaptionComposer.DefaultAspect(ch), access.Now));
            }
            else if (!variant.EditedByHand)
            {
                variant.Edit(caption, tags, variant.Aspect, access.Now);
            }
        }

        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return await DetailAsync(item, ct).ConfigureAwait(false);
    }

    public async Task<ContentDetailDto> SaveVariantAsync(Guid id, string channel, SaveVariantRequest body, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(body);
        var item = await EditableAsync(id, ct).ConfigureAwait(false);
        var variant = await VariantAsync(item, channel, ct).ConfigureAwait(false);
        variant.Edit(body.Caption, body.Hashtags, MediaService.ParseEnum<AspectRatio>(body.Aspect, "aspect"), access.Now, byHand: true);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return await DetailAsync(item, ct).ConfigureAwait(false);
    }

    /// <summary>
    /// The manual publishing package (ARCHITECTURE §8): caption, cropped image and step-by-step notes in one zip.
    /// Refused when the image's rights do not allow the channel.
    /// </summary>
    public async Task<(string FileName, byte[] Zip)> PackageAsync(Guid id, string channel, CancellationToken ct)
    {
        var item = await EditableAsync(id, ct).ConfigureAwait(false);
        var variant = await VariantAsync(item, channel, ct).ConfigureAwait(false);
        var image = await ImageAsync(item, ct).ConfigureAwait(false);
        if (image?.RightsProblem(variant.Channel, Today()) is { } problem)
        {
            throw new DomainException("rights", problem);
        }

        var units = await LoadUnitsAsync(ct).ConfigureAwait(false);
        var unit = Unit(units, item);
        var openUrl = OpenChannelUrl(units, item, variant.Channel);
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            var text = variant.Hashtags is null ? variant.Caption : $"{variant.Caption}\n\n{variant.Hashtags}";
            await WriteAsync(zip, "caption.txt", Encoding.UTF8.GetBytes(text), ct).ConfigureAwait(false);
            if (image is not null)
            {
                var bytes = await media.BytesAsync(image, variant.Aspect.ToString().ToLowerInvariant(), ct).ConfigureAwait(false);
                await WriteAsync(zip, $"image-{variant.Aspect.ToString().ToLowerInvariant()}.jpg", bytes, ct).ConfigureAwait(false);
            }

            string[] notes =
            [
                $"{unit.Name} · {variant.Channel} · {item.Title}",
                string.Empty,
                "Manual posting package. ComMP does not post to this channel for you.",
                "1. Open the channel" + (openUrl is null ? "." : $": {openUrl}"),
                "2. Upload the image from this package.",
                "3. Paste caption.txt.",
                "4. In ComMP, press \"Mark as published\" and paste the post link.",
                string.Empty,
                image is null ? "No image." : $"Image: {image.Creator} · {image.Licence}{(image.LicenceDetail is null ? string.Empty : $" ({image.LicenceDetail})")}",
                $"Alt text: {image?.AltText ?? "—"}",
                variant.Channel == Channel.WhatsApp ? "WhatsApp Status has no publishing API: post it from the phone." : string.Empty,
            ];
            await WriteAsync(zip, "README.txt", Encoding.UTF8.GetBytes(string.Join("\n", notes).TrimEnd()), ct).ConfigureAwait(false);
        }

        await audit.RecordAsync("content.package.downloaded", "ContentItem", item.Id, variant.Channel.ToString(), ct).ConfigureAwait(false);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return ($"{unit.Key}-{variant.Channel.ToString().ToLowerInvariant()}-{item.Id.ToString("N")[..8]}.zip", buffer.ToArray());
    }

    /// <summary>Records that an editor posted the item by hand (publishing history).</summary>
    public async Task<ContentDetailDto> MarkPublishedAsync(Guid id, string channel, MarkPublishedRequest body, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(body);
        var item = await FindAsync(id, ct).ConfigureAwait(false);
        await access.RequireAsync(Permissions.ContentPublish, ScopeOf(item), ct).ConfigureAwait(false);
        if (item.Status != ContentStatus.Published)
        {
            throw new DomainException("conflict", "Publish the item before marking a channel as posted.");
        }

        var variant = await VariantAsync(item, channel, ct).ConfigureAwait(false);
        var image = await ImageAsync(item, ct).ConfigureAwait(false);
        if (image?.RightsProblem(variant.Channel, Today()) is { } problem)
        {
            throw new DomainException("rights", problem);
        }

        db.PublicationRecords.Add(new PublicationRecord(Guid.Empty, item.Id, variant.Channel, PublicationMethod.Manual, user.PersonId, access.Now,
            body.ExternalUrl));
        await audit.RecordAsync("content.posted.manually", "ContentItem", item.Id, variant.Channel.ToString(), ct).ConfigureAwait(false);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return await DetailAsync(item, ct).ConfigureAwait(false);
    }

    private async Task<ContentItem> FindAsync(Guid id, CancellationToken ct) =>
        await db.ContentItems.FirstOrDefaultAsync(c => c.Id == id, ct).ConfigureAwait(false) ?? throw new NotFoundException("Content");

    private async Task<ContentItem> EditableAsync(Guid id, CancellationToken ct)
    {
        var item = await FindAsync(id, ct).ConfigureAwait(false);
        await access.RequireAsync(Permissions.ContentEdit, ScopeOf(item), ct).ConfigureAwait(false);
        return item;
    }

    private async Task<ChannelVariant> VariantAsync(ContentItem item, string channel, CancellationToken ct)
    {
        var ch = MediaService.ParseEnum<Channel>(channel, "channel");
        return await db.ChannelVariants.FirstOrDefaultAsync(v => v.ContentItemId == item.Id && v.Channel == ch, ct).ConfigureAwait(false)
            ?? throw new NotFoundException("Channel variant");
    }

    private async Task<MediaAsset?> ImageAsync(ContentItem item, CancellationToken ct) => item.ImageAssetId is { } imageId
        ? await db.MediaAssets.AsNoTracking().FirstOrDefaultAsync(a => a.Id == imageId, ct).ConfigureAwait(false)
        : null;

    private async Task<ContentFields> FieldsAsync(SaveContentRequest r, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(r);
        var orgId = await org.OrganizationIdAsync(ct).ConfigureAwait(false);
        if (r.SubOrganizationId is { } sub && !await db.SubOrganizations.AnyAsync(s => s.Id == sub && s.OrganizationId == orgId, ct).ConfigureAwait(false))
        {
            throw new DomainException("validation", "Unknown publishing unit.");
        }

        if (r.EventId is { } ev && !await db.Events.AnyAsync(e => e.Id == ev && e.OrganizationId == orgId, ct).ConfigureAwait(false))
        {
            throw new DomainException("validation", "Unknown event.");
        }

        if (r.ImageAssetId is { } img && !await db.MediaAssets.AnyAsync(a => a.Id == img && a.OrganizationId == orgId, ct).ConfigureAwait(false))
        {
            throw new DomainException("validation", "Unknown image.");
        }

        return new ContentFields(MediaService.ParseEnum<ContentKind>(r.Kind, "kind"), r.SubOrganizationId, r.Title, r.Body,
            r.Language, r.Category, r.Quote, r.QuoteAuthor, r.SourceCredit, MediaService.ParseEnum<LicenceBasis>(r.TextLicence, "licence"), r.CtaLabel,
            r.CtaUrl, r.EventId, r.ImageAssetId, r.Channels.Select(c => MediaService.ParseEnum<Channel>(c, "channel")).ToList(), r.PublishFromUtc,
            r.PublishUntilUtc);
    }

    private async Task<ContentDetailDto> DetailAsync(ContentItem item, CancellationToken ct)
    {
        var units = await LoadUnitsAsync(ct).ConfigureAwait(false);
        var image = await ImageAsync(item, ct).ConfigureAwait(false);
        var today = Today();
        var variants = await db.ChannelVariants.AsNoTracking().Where(v => v.ContentItemId == item.Id).ToListAsync(ct).ConfigureAwait(false);
        var history = await db.PublicationRecords.AsNoTracking().Where(p => p.ContentItemId == item.Id)
            .GroupJoin(db.People.AsNoTracking(), p => p.PublishedByPersonId, person => person.Id, (p, people) => new { p, people })
            .SelectMany(x => x.people.DefaultIfEmpty(), (x, person) => new { x.p, Name = person == null ? null : person.GivenName + " " + person.FamilyName })
            .OrderByDescending(x => x.p.PublishedAtUtc).ToListAsync(ct).ConfigureAwait(false);
        var eventTitle = item.EventId is { } ev
            ? await db.Events.AsNoTracking().Where(e => e.Id == ev).Select(e => e.Title).FirstOrDefaultAsync(ct).ConfigureAwait(false)
            : null;
        var scope = ScopeOf(item);

        return new ContentDetailDto(item.Id, item.Kind.ToString(), Unit(units, item), item.Title, item.Body, item.Language, item.Category, item.Quote,
            item.QuoteAuthor, item.SourceCredit, item.TextLicence.ToString(), item.CtaLabel, item.CtaUrl, item.EventId, eventTitle,
            image is null ? null : MediaService.ToDto(image), Names(item.Channels), item.PublishFromUtc, item.PublishUntilUtc, item.Status.ToString(),
            item.PublishedAtUtc, PublicUrl(item),
            variants.OrderBy(v => v.Channel).Select(v => new VariantDto(v.Channel.ToString(), v.Caption, v.Hashtags, v.Aspect.ToString(), v.EditedByHand,
                v.UpdatedAtUtc, image is null ? null : MediaService.UrlOf(image.Id, v.Aspect.ToString().ToLowerInvariant()), OpenChannelUrl(units, item, v.Channel),
                image?.RightsProblem(v.Channel, today))).ToList(),
            history.Select(h => new PublicationDto(h.p.Channel.ToString(), h.p.Method.ToString(), h.p.PublishedAtUtc, h.Name, h.p.ExternalUrl)).ToList(),
            new ContentCapabilitiesDto(await access.HasAsync(Permissions.ContentEdit, scope, ct).ConfigureAwait(false),
                await access.HasAsync(Permissions.ContentPublish, scope, ct).ConfigureAwait(false)));
    }

    private async Task<IReadOnlyList<PublicContentDto>> ToPublicAsync(IReadOnlyList<ContentItem> items, CancellationToken ct)
    {
        var units = await LoadUnitsAsync(ct).ConfigureAwait(false);
        var imageIds = items.Where(i => i.ImageAssetId is not null).Select(i => i.ImageAssetId!.Value).Distinct().ToList();
        var images = await db.MediaAssets.AsNoTracking().Where(a => imageIds.Contains(a.Id)).ToDictionaryAsync(a => a.Id, ct).ConfigureAwait(false);
        return items.Select(c =>
        {
            var img = c.ImageAssetId is { } id && images.TryGetValue(id, out var a)
                ? new PublicImageDto(MediaService.UrlOf(a.Id), a.AltText, a.Creator, a.Width, a.Height)
                : null;
            return new PublicContentDto(c.Id, c.Kind.ToString(), Unit(units, c), c.Title, c.Body, c.Language, c.Category, c.Quote, c.QuoteAuthor,
                c.SourceCredit, c.CtaLabel, c.CtaUrl, c.EventId, img, c.PublishFromUtc ?? c.PublishedAtUtc ?? c.CreatedAtUtc);
        }).ToList();
    }

    private async Task<PromoEvent?> PromoAsync(ContentItem item, CancellationToken ct)
    {
        if (item.EventId is not { } ev)
        {
            return null;
        }

        var e = await db.Events.AsNoTracking().FirstOrDefaultAsync(x => x.Id == ev, ct).ConfigureAwait(false);
        if (e is null)
        {
            return null;
        }

        var zone = TimeZoneInfo.FindSystemTimeZoneById(product.Value.TimeZone);
        return new PromoEvent(e.Title, TimeZoneInfo.ConvertTime(e.StartsAtUtc, zone), e.Location);
    }

    /// <summary>Organization first, then sub-organizations; keyed by sub-organization id (Guid.Empty for the organization).</summary>
    private async Task<Dictionary<Guid, PublishingUnitDto>> LoadUnitsAsync(CancellationToken ct)
    {
        var orgId = await org.OrganizationIdAsync(ct).ConfigureAwait(false);
        var organization = await db.Organizations.AsNoTracking().FirstAsync(o => o.Id == orgId, ct).ConfigureAwait(false);
        var subs = await db.SubOrganizations.AsNoTracking().Where(s => s.OrganizationId == orgId).OrderBy(s => s.Name).ToListAsync(ct).ConfigureAwait(false);
        var result = new Dictionary<Guid, PublishingUnitDto> { [Guid.Empty] = UnitDto(organization.Slug, organization.Name, null) };
        foreach (var s in subs)
        {
            result[s.Id] = UnitDto(s.Slug, s.Name, s.Id);
        }

        return result;
    }

    private PublishingUnitDto UnitDto(string slug, string name, Guid? subId)
    {
        var b = options.Value.PublishingUnits.GetValueOrDefault(slug);
        return new PublishingUnitDto(slug, string.IsNullOrWhiteSpace(b?.DisplayName) ? name : b.DisplayName, subId, b?.Primary ?? "#333333",
            b?.OnPrimary ?? "#FFFFFF", b?.Accent ?? "#999999");
    }

    private static PublishingUnitDto Unit(Dictionary<Guid, PublishingUnitDto> units, ContentItem c) => units[c.SubOrganizationId ?? Guid.Empty];

    private PublishingUnitBrand? Brand(Dictionary<Guid, PublishingUnitDto> units, ContentItem c) =>
        options.Value.PublishingUnits.GetValueOrDefault(Unit(units, c).Key);

    private string? OpenChannelUrl(Dictionary<Guid, PublishingUnitDto> units, ContentItem c, Channel ch) =>
        Brand(units, c)?.ChannelLinks.GetValueOrDefault(ch.ToString());

    private string PublicUrl(ContentItem c) => $"{options.Value.PublicSiteUrl.TrimEnd('/')}/c/{c.Id}";

    private DateOnly Today() =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(access.Now, TimeZoneInfo.FindSystemTimeZoneById(product.Value.TimeZone)).DateTime);

    private static List<string> Names(IEnumerable<Channel> channels) => channels.Select(c => c.ToString()).ToList();

    private static async Task WriteAsync(ZipArchive zip, string name, byte[] bytes, CancellationToken ct)
    {
        var entry = zip.CreateEntry(name, CompressionLevel.Optimal);
        var stream = await entry.OpenAsync(ct).ConfigureAwait(false);
        await using (stream.ConfigureAwait(false))
        {
            await stream.WriteAsync(bytes, ct).ConfigureAwait(false);
        }
    }
}
