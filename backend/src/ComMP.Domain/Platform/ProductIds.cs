namespace ComMP.Domain.Platform;

/// <summary>
/// The products that share this codebase. Each runs on its own infrastructure
/// and database (owner decision O-1); nothing else is shared between them.
/// </summary>
public static class ProductIds
{
    public const string Af = "ComMP.AF";
    public const string Budox = "ComMP.Budox";

    public static IReadOnlyCollection<string> All { get; } = [Af, Budox];

    public static bool IsKnown(string? productId) =>
        productId is not null && All.Contains(productId, StringComparer.Ordinal);
}
