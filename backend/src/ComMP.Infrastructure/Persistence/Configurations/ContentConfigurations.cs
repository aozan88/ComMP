using ComMP.Domain.Content;
using ComMP.Domain.Events;
using ComMP.Domain.Organization;
using ComMP.Domain.People;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ComMP.Infrastructure.Persistence.Configurations;

internal sealed class MediaAssetConfiguration : IEntityTypeConfiguration<MediaAsset>
{
    public void Configure(EntityTypeBuilder<MediaAsset> b)
    {
        b.ToTable("media_asset");
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.StorageKey).HasMaxLength(200);
        b.HasIndex(x => x.StorageKey).IsUnique();
        b.Property(x => x.ContentType).HasMaxLength(50);
        b.Property(x => x.AltText).HasMaxLength(300);
        b.Property(x => x.Creator).HasMaxLength(200);
        b.Property(x => x.LicenceDetail).HasMaxLength(300);
        b.Property(x => x.EvidenceReference).HasMaxLength(300);
        b.PrimitiveCollection(x => x.AllowedChannels).ElementType(e => e.HasConversion<string>());
        b.HasOne<OrganizationUnit>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Person>().WithMany().HasForeignKey(x => x.UploadedByPersonId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ContentItemConfiguration : IEntityTypeConfiguration<ContentItem>
{
    public void Configure(EntityTypeBuilder<ContentItem> b)
    {
        b.ToTable("content_item");
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Title).HasMaxLength(150);
        b.Property(x => x.Body).HasMaxLength(4000);
        b.Property(x => x.Language).HasMaxLength(8);
        b.Property(x => x.Category).HasMaxLength(50);
        b.Property(x => x.Quote).HasMaxLength(500);
        b.Property(x => x.QuoteAuthor).HasMaxLength(150);
        b.Property(x => x.SourceCredit).HasMaxLength(300);
        b.Property(x => x.CtaLabel).HasMaxLength(60);
        b.Property(x => x.CtaUrl).HasMaxLength(500);
        b.PrimitiveCollection(x => x.Channels).ElementType(e => e.HasConversion<string>());
        b.HasIndex(x => new { x.Status, x.PublishedAtUtc });
        b.HasOne<OrganizationUnit>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<SubOrganization>().WithMany().HasForeignKey(x => x.SubOrganizationId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<CommunityEvent>().WithMany().HasForeignKey(x => x.EventId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<MediaAsset>().WithMany().HasForeignKey(x => x.ImageAssetId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Person>().WithMany().HasForeignKey(x => x.CreatedByPersonId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Person>().WithMany().HasForeignKey(x => x.PublishedByPersonId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ChannelVariantConfiguration : IEntityTypeConfiguration<ChannelVariant>
{
    public void Configure(EntityTypeBuilder<ChannelVariant> b)
    {
        b.ToTable("channel_variant");
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Caption).HasMaxLength(2200);
        b.Property(x => x.Hashtags).HasMaxLength(300);
        b.HasIndex(x => new { x.ContentItemId, x.Channel }).IsUnique();
        b.HasOne<ContentItem>().WithMany().HasForeignKey(x => x.ContentItemId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class PublicationRecordConfiguration : IEntityTypeConfiguration<PublicationRecord>
{
    public void Configure(EntityTypeBuilder<PublicationRecord> b)
    {
        b.ToTable("publication_record");
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.ExternalUrl).HasMaxLength(500);
        b.HasIndex(x => new { x.ContentItemId, x.PublishedAtUtc });
        b.HasOne<ContentItem>().WithMany().HasForeignKey(x => x.ContentItemId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<Person>().WithMany().HasForeignKey(x => x.PublishedByPersonId).OnDelete(DeleteBehavior.Restrict);
    }
}
