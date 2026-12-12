using ComMP.Domain.Platform;

namespace ComMP.UnitTests;

public sealed class ProductInstanceTests
{
    [Fact]
    public void Claim_records_known_product_in_utc()
    {
        var now = new DateTimeOffset(2026, 12, 12, 9, 0, 0, TimeSpan.Zero);
        var instance = ProductInstance.Claim(ProductIds.Budox, now);
        Assert.Equal(ProductIds.Budox, instance.ProductId);
        Assert.Equal(now, instance.ClaimedAtUtc);
    }

    [Fact]
    public void Claim_rejects_unknown_product() =>
        Assert.Throws<ArgumentException>(() => ProductInstance.Claim("ComMP.Shared", DateTimeOffset.UtcNow));

    [Fact]
    public void Claim_rejects_local_time() =>
        Assert.Throws<ArgumentException>(() => ProductInstance.Claim(ProductIds.Af, new DateTimeOffset(2026, 12, 12, 12, 0, 0, TimeSpan.FromHours(3))));
}
