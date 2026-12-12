namespace ComMP.Domain.Platform;

/// <summary>
/// Marks which product a database belongs to. Written once by the migrator;
/// the API refuses to report ready when the configured product differs.
/// </summary>
public sealed class ProductInstance
{
    private ProductInstance(string productId, DateTimeOffset claimedAtUtc)
    {
        ProductId = productId;
        ClaimedAtUtc = claimedAtUtc;
    }

    public string ProductId { get; private set; }

    public DateTimeOffset ClaimedAtUtc { get; private set; }

    public static ProductInstance Claim(string productId, DateTimeOffset nowUtc)
    {
        if (!ProductIds.IsKnown(productId))
        {
            throw new ArgumentException($"Unknown product id '{productId}'.", nameof(productId));
        }

        if (nowUtc.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException("Timestamps are stored in UTC.", nameof(nowUtc));
        }

        return new ProductInstance(productId, nowUtc);
    }
}
