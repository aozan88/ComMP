using ComMP.Domain.Common;

namespace ComMP.Domain.Finance;

public enum ObligationStatus
{
    Expected = 1,
    PartiallyPaid = 2,
    Paid = 3,
    Overdue = 4,
    Exempt = 5,
    Refunded = 6,
}

/// <summary>
/// What one person owes for one purpose (FIN-02). Status is derived from allocations, never set by
/// hand; payment status shown elsewhere is read from here (D-07).
/// </summary>
public sealed class Obligation : Entity
{
    private Obligation() { Description = Currency = string.Empty; }

    public Obligation(Guid id, Guid organizationId, Guid personId, Guid purposeId, Guid? duesPlanId, string description, decimal amount, string currency,
        DateOnly dueOn, DateTimeOffset createdAtUtc) : base(id)
    {
        OrganizationId = organizationId;
        PersonId = personId;
        PurposeId = purposeId;
        DuesPlanId = duesPlanId;
        Description = Guard.Required(description, nameof(Description), 200);
        Amount = MoneyGuard.Positive(amount, nameof(Amount));
        Currency = MoneyGuard.Currency(currency);
        DueOn = dueOn;
        CreatedAtUtc = Guard.Utc(createdAtUtc, nameof(createdAtUtc));
    }

    public Guid OrganizationId { get; private set; }

    public Guid PersonId { get; private set; }

    public Guid PurposeId { get; private set; }

    public Guid? DuesPlanId { get; private set; }

    public string Description { get; private set; }

    public decimal Amount { get; private set; }

    public string Currency { get; private set; }

    public DateOnly DueOn { get; private set; }

    /// <summary>Sum of payment allocations, net of refunds.</summary>
    public decimal PaidAmount { get; private set; }

    public decimal RefundedAmount { get; private set; }

    public DateTimeOffset? ExemptedAtUtc { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public decimal Outstanding => ExemptedAtUtc is null ? Math.Max(0, Amount - PaidAmount) : 0;

    public ObligationStatus StatusOn(DateOnly today) =>
        ExemptedAtUtc is not null ? ObligationStatus.Exempt
        : PaidAmount >= Amount ? ObligationStatus.Paid
        : PaidAmount == 0 && RefundedAmount > 0 ? ObligationStatus.Refunded
        : PaidAmount > 0 ? ObligationStatus.PartiallyPaid
        : DueOn < today ? ObligationStatus.Overdue
        : ObligationStatus.Expected;

    /// <summary>Applies part of a payment; returns the amount actually allocated (never more than outstanding).</summary>
    public decimal Allocate(decimal amount, string currency)
    {
        if (currency != Currency)
        {
            throw new DomainException("validation", "The payment currency does not match the obligation.");
        }

        if (ExemptedAtUtc is not null)
        {
            throw new DomainException("conflict", "The obligation is exempt.");
        }

        var applied = Math.Min(MoneyGuard.Positive(amount, nameof(amount)), Outstanding);
        PaidAmount += applied;
        return applied;
    }

    public void Refund(decimal amount)
    {
        if (amount <= 0 || amount > PaidAmount)
        {
            throw new DomainException("validation", "The refund exceeds what was paid.");
        }

        PaidAmount -= amount;
        RefundedAmount += amount;
    }

    public void Exempt(DateTimeOffset nowUtc)
    {
        if (PaidAmount > 0)
        {
            throw new DomainException("conflict", "A paid obligation cannot be exempted; refund it first.");
        }

        ExemptedAtUtc = Guard.Utc(nowUtc, nameof(nowUtc));
    }
}
