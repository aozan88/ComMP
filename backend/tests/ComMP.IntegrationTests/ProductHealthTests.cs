using System.Net;
using System.Net.Http.Json;
using ComMP.Application.Platform;

namespace ComMP.IntegrationTests;

public sealed class ProductHealthTests
{
    public static TheoryData<string, string> Products => new() { { "af", "ComMP.AF" }, { "budox", "ComMP.Budox" } };

    [Theory]
    [MemberData(nameof(Products))]
    public async Task Migrated_product_reports_healthy_with_its_own_identity(string product, string productId)
    {
        await using var factory = TestProducts.CreateFactory(product);
        await TestProducts.MigrateAsync(factory);
        using var client = factory.CreateClient();
        var ct = TestContext.Current.CancellationToken;

        var status = await client.GetFromJsonAsync<SystemStatus>("/api/system/status", ct);

        Assert.NotNull(status);
        Assert.Equal(productId, status.ProductId);
        Assert.Equal(product, status.ProductKey);
        Assert.Equal(product, status.Theme);
        Assert.Equal("Healthy", status.Status);
        Assert.Equal(TimeSpan.Zero, status.ServerTimeUtc.Offset);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/ready", ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/live", ct)).StatusCode);
    }

    [Fact]
    public async Task Af_api_pointed_at_the_budox_database_is_not_ready()
    {
        var ct = TestContext.Current.CancellationToken;
        await using (var budox = TestProducts.CreateFactory("budox"))
        {
            await TestProducts.MigrateAsync(budox);
        }

        await using var factory = TestProducts.CreateFactory("af", new Dictionary<string, string?>
        {
            ["ConnectionStrings:Default"] = TestProducts.Connection("budox", "Default"),
        });
        using var client = factory.CreateClient();

        var status = await client.GetFromJsonAsync<SystemStatus>("/api/system/status", ct);

        Assert.NotNull(status);
        Assert.Equal("ProductMismatch", status.Database);
        Assert.Equal("Unhealthy", status.Status);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.GetAsync("/health/ready", ct)).StatusCode);
    }

    [Fact]
    public async Task Migrator_refuses_a_database_claimed_by_the_other_product()
    {
        await using var factory = TestProducts.CreateFactory("af", new Dictionary<string, string?>
        {
            ["ConnectionStrings:Migrations"] = TestProducts.Connection("budox", "Migrations"),
        });

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => TestProducts.MigrateAsync(factory));
        Assert.Contains("belongs to ComMP.Budox", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Unreachable_database_is_reported_not_thrown()
    {
        await using var factory = TestProducts.CreateFactory("af", new Dictionary<string, string?>
        {
            ["ConnectionStrings:Default"] = "Host=localhost;Port=1;Database=none;Username=none;Password=none;Timeout=2",
        });
        using var client = factory.CreateClient();

        var status = await client.GetFromJsonAsync<SystemStatus>("/api/system/status", TestContext.Current.CancellationToken);

        Assert.NotNull(status);
        Assert.Equal("Unreachable", status.Database);
    }

    [Fact]
    public async Task Correlation_id_is_echoed_or_created()
    {
        await using var factory = TestProducts.CreateFactory("af");
        using var client = factory.CreateClient();
        var ct = TestContext.Current.CancellationToken;

        using var request = new HttpRequestMessage(HttpMethod.Get, "/health/live");
        request.Headers.Add("X-Correlation-Id", "test-correlation-1234");
        var echoed = await client.SendAsync(request, ct);
        var created = await client.GetAsync("/health/live", ct);

        Assert.Equal("test-correlation-1234", echoed.Headers.GetValues("X-Correlation-Id").Single());
        Assert.Matches("^[a-f0-9]{32}$", created.Headers.GetValues("X-Correlation-Id").Single());
    }
}
