namespace ComMP.Domain.Common;

internal static class Guard
{
    public static string Required(string? value, string name, int maxLength = 200)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            throw new DomainException("validation", $"{name} is required.");
        }

        if (trimmed.Length > maxLength)
        {
            throw new DomainException("validation", $"{name} must be at most {maxLength} characters.");
        }

        return trimmed;
    }

    public static string? Optional(string? value, string name, int maxLength = 200)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return null;
        }

        return trimmed.Length > maxLength
            ? throw new DomainException("validation", $"{name} must be at most {maxLength} characters.")
            : trimmed;
    }

    public static DateTimeOffset Utc(DateTimeOffset value, string name) =>
        value.Offset == TimeSpan.Zero ? value : throw new ArgumentException($"{name} must be UTC.", name);
}
