using ComMP.Domain.Common;

namespace ComMP.Domain.Finance;

public enum PurposeCategory
{
    Dues = 1,
    CourseFee = 2,
    Donation = 3,
    EventFee = 4,
    Sales = 5,
}

/// <summary>
/// A settlement destination or ledger account (FIN-07), owned by a legal recipient. Several purposes
/// may map to one account; ComMP never holds or routes funds itself.
/// </summary>
public sealed class FinancialAccount : Entity
{
    private FinancialAccount() { Name = LegalRecipient = Currency = string.Empty; }

    public FinancialAccount(Guid id, Guid organizationId, string name, string legalRecipient, string currency) : base(id)
    {
        OrganizationId = organizationId;
        Name = Guard.Required(name, nameof(Name), 120);
        LegalRecipient = Guard.Required(legalRecipient, nameof(LegalRecipient), 200);
        Currency = MoneyGuard.Currency(currency);
    }

    public Guid OrganizationId { get; private set; }

    public string Name { get; private set; }

    /// <summary>The association, sub-organization entity or company that legally receives the money.</summary>
    public string LegalRecipient { get; private set; }

    public string Currency { get; private set; }
}

/// <summary>Why money is owed (FIN-06): dues, course fee, donation … mapped to one financial account.</summary>
public sealed class FinancialPurpose : Entity
{
    private FinancialPurpose() { Key = Name = string.Empty; }

    public FinancialPurpose(Guid id, Guid organizationId, Guid? subOrganizationId, string key, string name, PurposeCategory category, Guid financialAccountId)
        : base(id)
    {
        OrganizationId = organizationId;
        SubOrganizationId = subOrganizationId;
        Key = Guard.Required(key, nameof(Key), 64);
        Name = Guard.Required(name, nameof(Name), 120);
        Category = category;
        FinancialAccountId = financialAccountId;
    }

    public Guid OrganizationId { get; private set; }

    /// <summary>A purpose of a sub-organization (e.g. GEA donations) is scoped there for Finance roles.</summary>
    public Guid? SubOrganizationId { get; private set; }

    public string Key { get; private set; }

    public string Name { get; private set; }

    public PurposeCategory Category { get; private set; }

    public Guid FinancialAccountId { get; private set; }
}

public enum Recurrence
{
    Once = 1,
    Monthly = 2,
    Yearly = 3,
}

/// <summary>A dues plan or fee (FIN-01): amount, currency, recurrence and effective dates for one purpose.</summary>
public sealed class DuesPlan : Entity
{
    private DuesPlan() { Name = Currency = string.Empty; }

    public DuesPlan(Guid id, Guid purposeId, string name, decimal amount, string currency, Recurrence recurrence, DateOnly effectiveFrom, DateOnly? effectiveTo, Guid? courseId)
        : base(id)
    {
        PurposeId = purposeId;
        Name = Guard.Required(name, nameof(Name), 120);
        Amount = MoneyGuard.Positive(amount, nameof(Amount));
        Currency = MoneyGuard.Currency(currency);
        Recurrence = recurrence;
        if (effectiveTo is not null && effectiveTo < effectiveFrom)
        {
            throw new DomainException("validation", "The plan cannot end before it starts.");
        }

        EffectiveFrom = effectiveFrom;
        EffectiveTo = effectiveTo;
        CourseId = courseId;
    }

    public Guid PurposeId { get; private set; }

    public string Name { get; private set; }

    public decimal Amount { get; private set; }

    public string Currency { get; private set; }

    public Recurrence Recurrence { get; private set; }

    public DateOnly EffectiveFrom { get; private set; }

    public DateOnly? EffectiveTo { get; private set; }

    public Guid? CourseId { get; private set; }

    public bool IsEffectiveOn(DateOnly day) => day >= EffectiveFrom && (EffectiveTo is null || day <= EffectiveTo);
}
