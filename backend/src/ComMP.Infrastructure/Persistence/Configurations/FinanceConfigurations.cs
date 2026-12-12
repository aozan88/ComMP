using ComMP.Domain.Courses;
using ComMP.Domain.Finance;
using ComMP.Domain.Organization;
using ComMP.Domain.People;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ComMP.Infrastructure.Persistence.Configurations;

internal static class MoneyColumns
{
    public static void Money<T>(this EntityTypeBuilder<T> b, string amount, string currency = "Currency") where T : class
    {
        b.Property<decimal>(amount).HasPrecision(12, 2);
        b.Property<string>(currency).HasMaxLength(3).IsFixedLength();
    }
}

internal sealed class FinancialAccountConfiguration : IEntityTypeConfiguration<FinancialAccount>
{
    public void Configure(EntityTypeBuilder<FinancialAccount> b)
    {
        b.ToTable("financial_account");
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Name).HasMaxLength(120);
        b.Property(x => x.LegalRecipient).HasMaxLength(200);
        b.Property(x => x.Currency).HasMaxLength(3).IsFixedLength();
        b.HasOne<OrganizationUnit>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class FinancialPurposeConfiguration : IEntityTypeConfiguration<FinancialPurpose>
{
    public void Configure(EntityTypeBuilder<FinancialPurpose> b)
    {
        b.ToTable("financial_purpose");
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Key).HasMaxLength(64);
        b.Property(x => x.Name).HasMaxLength(120);
        b.Property(x => x.Category).HasConversion<string>().HasMaxLength(16);
        b.HasIndex(x => new { x.OrganizationId, x.Key }).IsUnique();
        b.HasOne<SubOrganization>().WithMany().HasForeignKey(x => x.SubOrganizationId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<FinancialAccount>().WithMany().HasForeignKey(x => x.FinancialAccountId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class DuesPlanConfiguration : IEntityTypeConfiguration<DuesPlan>
{
    public void Configure(EntityTypeBuilder<DuesPlan> b)
    {
        b.ToTable("dues_plan");
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Name).HasMaxLength(120);
        b.Money(nameof(DuesPlan.Amount));
        b.Property(x => x.Recurrence).HasConversion<string>().HasMaxLength(16);
        b.HasOne<FinancialPurpose>().WithMany().HasForeignKey(x => x.PurposeId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Course>().WithMany().HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.SetNull);
    }
}

internal sealed class ObligationConfiguration : IEntityTypeConfiguration<Obligation>
{
    public void Configure(EntityTypeBuilder<Obligation> b)
    {
        b.ToTable("obligation");
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Description).HasMaxLength(200);
        b.Money(nameof(Obligation.Amount));
        b.Property(x => x.PaidAmount).HasPrecision(12, 2);
        b.Property(x => x.RefundedAmount).HasPrecision(12, 2);
        b.Ignore(x => x.Outstanding);
        // xmin: concurrent allocations to one obligation cannot both win.
        b.Property<uint>("Version").HasColumnName("xmin").HasColumnType("xid").IsRowVersion();
        b.HasOne<Person>().WithMany().HasForeignKey(x => x.PersonId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<FinancialPurpose>().WithMany().HasForeignKey(x => x.PurposeId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<DuesPlan>().WithMany().HasForeignKey(x => x.DuesPlanId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.PersonId, x.DueOn });
    }
}

internal sealed class PaymentAttemptConfiguration : IEntityTypeConfiguration<PaymentAttempt>
{
    public void Configure(EntityTypeBuilder<PaymentAttempt> b)
    {
        b.ToTable("payment_attempt");
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Provider).HasMaxLength(32);
        b.Money(nameof(PaymentAttempt.Amount));
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);
        b.Property(x => x.FailureReason).HasMaxLength(200);
        b.Property<uint>("Version").HasColumnName("xmin").HasColumnType("xid").IsRowVersion();
        b.HasOne<Obligation>().WithMany().HasForeignKey(x => x.ObligationId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class PaymentTransactionConfiguration : IEntityTypeConfiguration<PaymentTransaction>
{
    public void Configure(EntityTypeBuilder<PaymentTransaction> b)
    {
        b.ToTable("payment_transaction");
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Kind).HasConversion<string>().HasMaxLength(16);
        b.Property(x => x.Method).HasConversion<string>().HasMaxLength(16);
        b.Money(nameof(PaymentTransaction.Amount));
        b.Property(x => x.Provider).HasMaxLength(32);
        b.Property(x => x.ProviderTransactionId).HasMaxLength(100);
        b.Property(x => x.ExternalReference).HasMaxLength(100);
        // Idempotency: one ledger row per provider transaction.
        b.HasIndex(x => new { x.Provider, x.ProviderTransactionId }).IsUnique().HasFilter("provider_transaction_id IS NOT NULL");
        b.HasIndex(x => x.PersonId);
        b.HasOne<PaymentAttempt>().WithMany().HasForeignKey(x => x.AttemptId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class PaymentAllocationConfiguration : IEntityTypeConfiguration<PaymentAllocation>
{
    public void Configure(EntityTypeBuilder<PaymentAllocation> b)
    {
        b.ToTable("payment_allocation");
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Amount).HasPrecision(12, 2);
        b.HasOne<PaymentTransaction>().WithMany().HasForeignKey(x => x.TransactionId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<Obligation>().WithMany().HasForeignKey(x => x.ObligationId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class WebhookDeliveryConfiguration : IEntityTypeConfiguration<WebhookDelivery>
{
    public void Configure(EntityTypeBuilder<WebhookDelivery> b)
    {
        b.ToTable("webhook_delivery");
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Provider).HasMaxLength(32);
        b.Property(x => x.EventId).HasMaxLength(100);
        b.Property(x => x.EventType).HasMaxLength(64);
        b.Property(x => x.Outcome).HasMaxLength(64);
        b.Property(x => x.PayloadSha256).HasMaxLength(64);
        b.HasIndex(x => new { x.Provider, x.EventId }).IsUnique();
    }
}
