using ComMP.Domain.People;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ComMP.Infrastructure.Persistence.Configurations;

internal sealed class PersonConfiguration : IEntityTypeConfiguration<Person>
{
    public void Configure(EntityTypeBuilder<Person> b)
    {
        b.ToTable("person");
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.GivenName).HasMaxLength(100);
        b.Property(x => x.FamilyName).HasMaxLength(100);
        b.Property(x => x.PreferredLanguage).HasMaxLength(10);
        b.Ignore(x => x.DisplayName);
        b.HasMany(x => x.Contacts).WithOne().HasForeignKey(c => c.PersonId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.Contacts).UsePropertyAccessMode(PropertyAccessMode.Field);
        b.Property(x => x.Source).HasMaxLength(100);
        b.Property(x => x.Engagement).HasMaxLength(64);
        b.Property(x => x.ParticipationTendency).HasMaxLength(64);
        b.Property(x => x.DevelopmentStage).HasMaxLength(64);
        b.HasOne<Domain.Organization.Branch>().WithMany().HasForeignKey(x => x.RegisteredBranchId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Person>().WithMany().HasForeignKey(x => x.ResponsiblePersonId).OnDelete(DeleteBehavior.SetNull);
        b.HasIndex(x => x.RegisteredBranchId);
        b.HasIndex(x => x.NextFollowUpOn);
    }
}

internal sealed class ContactPointConfiguration : IEntityTypeConfiguration<ContactPoint>
{
    public void Configure(EntityTypeBuilder<ContactPoint> b)
    {
        b.ToTable("contact_point");
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Value).HasMaxLength(254);
        // Not unique: families may share a phone or e-mail (D-27).
        b.HasIndex(x => new { x.Kind, x.Value });
    }
}

internal sealed class FollowUpConfiguration : IEntityTypeConfiguration<FollowUp>
{
    public void Configure(EntityTypeBuilder<FollowUp> b)
    {
        b.ToTable("follow_up");
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Engagement).HasMaxLength(64);
        b.Property(x => x.ParticipationTendency).HasMaxLength(64);
        b.Property(x => x.DevelopmentStage).HasMaxLength(64);
        b.Property(x => x.Action).HasMaxLength(64);
        b.Property(x => x.Summary).HasMaxLength(2000);
        b.Property(x => x.PrivateNote).HasMaxLength(4000);
        b.Property<List<string>>("_observations").HasColumnName("observations");
        b.Ignore(x => x.Observations);
        b.Ignore(x => x.HasPrivateNote);
        b.HasOne<Person>().WithMany().HasForeignKey(x => x.PersonId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<Person>().WithMany().HasForeignKey(x => x.AuthorPersonId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.PersonId, x.RecordedAtUtc });
    }
}

internal sealed class PrivacyNoticeAcknowledgementConfiguration : IEntityTypeConfiguration<PrivacyNoticeAcknowledgement>
{
    public void Configure(EntityTypeBuilder<PrivacyNoticeAcknowledgement> b)
    {
        b.ToTable("privacy_notice_acknowledgement");
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.NoticeVersion).HasMaxLength(32);
        b.Property(x => x.Language).HasMaxLength(10);
        b.HasOne<Person>().WithMany().HasForeignKey(x => x.PersonId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => x.PersonId);
    }
}

internal sealed class ConsentRecordConfiguration : IEntityTypeConfiguration<ConsentRecord>
{
    public void Configure(EntityTypeBuilder<ConsentRecord> b)
    {
        b.ToTable("consent_record");
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Purpose).HasMaxLength(64);
        b.Property(x => x.Version).HasMaxLength(32);
        b.Property(x => x.Language).HasMaxLength(10);
        b.Ignore(x => x.IsActive);
        b.HasOne<Person>().WithMany().HasForeignKey(x => x.PersonId).OnDelete(DeleteBehavior.Cascade);
        // One active consent per purpose and person; withdrawn ones stay as history.
        b.HasIndex(x => new { x.PersonId, x.Purpose }).IsUnique().HasFilter("withdrawn_at_utc IS NULL");
    }
}
