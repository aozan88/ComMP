using ComMP.Domain.Common;

namespace ComMP.Domain.Finance;

/// <summary>Amount checks: decimal with a three-letter ISO 4217 currency code; never floating point.</summary>
public static class MoneyGuard
{
    public static decimal Positive(decimal amount, string name)
    {
        if (amount <= 0 || decimal.Round(amount, 2) != amount)
        {
            throw new DomainException("validation", $"{name} must be positive with at most two decimals.");
        }

        return amount;
    }

    public static string Currency(string currency)
    {
        var c = Guard.Required(currency, nameof(currency), 3).ToUpperInvariant();
        if (c.Length != 3 || !c.All(char.IsAsciiLetterUpper))
        {
            throw new DomainException("validation", "Currency must be a three-letter ISO code.");
        }

        return c;
    }
}
