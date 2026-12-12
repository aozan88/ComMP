using System.Globalization;
using System.Text;
using ComMP.Domain.Common;

namespace ComMP.Domain.People;

public enum ContactKind
{
    Email = 1,
    Phone = 2,
}

public sealed class ContactPoint : Entity
{
    private ContactPoint() { Value = string.Empty; }

    internal ContactPoint(Guid personId, ContactKind kind, string normalizedValue, bool isPrimary)
    {
        PersonId = personId;
        Kind = kind;
        Value = normalizedValue;
        IsPrimary = isPrimary;
    }

    public Guid PersonId { get; private set; }

    public ContactKind Kind { get; private set; }

    public string Value { get; private set; }

    public bool IsPrimary { get; private set; }

    /// <summary>Lower-case e-mail; phone as + and digits only.</summary>
    public static string Normalize(ContactKind kind, string value)
    {
        var raw = Guard.Required(value, "Contact", 254);
        switch (kind)
        {
            case ContactKind.Email:
                var email = raw.ToLowerInvariant();
                var at = email.IndexOf('@', StringComparison.Ordinal);
                if (at <= 0 || at != email.LastIndexOf('@') || at == email.Length - 1 || email.Contains(' ', StringComparison.Ordinal))
                {
                    throw new DomainException("validation", "E-mail address is not valid.");
                }

                return email;
            case ContactKind.Phone:
                var sb = new StringBuilder();
                foreach (var ch in raw)
                {
                    if (char.IsDigit(ch))
                    {
                        sb.Append(ch);
                    }
                }

                if (sb.Length is < 8 or > 15)
                {
                    throw new DomainException("validation", "Phone number is not valid.");
                }

                return "+" + sb.ToString();
            default:
                throw new DomainException("validation", string.Create(CultureInfo.InvariantCulture, $"Unknown contact kind {kind}."));
        }
    }

    /// <summary>Guesses the kind of a login identifier typed by a user.</summary>
    public static (ContactKind Kind, string Value) Parse(string value)
    {
        var raw = Guard.Required(value, "Contact", 254);
        var kind = raw.Contains('@', StringComparison.Ordinal) ? ContactKind.Email : ContactKind.Phone;
        return (kind, Normalize(kind, raw));
    }
}
