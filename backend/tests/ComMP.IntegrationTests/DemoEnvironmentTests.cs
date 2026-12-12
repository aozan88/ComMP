using System.Net;
using System.Net.Http.Json;
using ComMP.Api.Endpoints;

namespace ComMP.IntegrationTests;

/// <summary>Hosted demo environment (D-35, D-36): key-protected code inbox, no development inbox.</summary>
public sealed class DemoEnvironmentTests
{
    private const string Ayse = "ayse@af.example.test";
    private const string InboxKey = "demo-inbox-test-key-0123456789abcdef0123";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static Dictionary<string, string?> DemoSettings(string? inboxKey = InboxKey) => new()
    {
        ["ConnectionStrings:Default"] = TestProducts.Connection("af", "Default"),
        ["ConnectionStrings:Migrations"] = TestProducts.Connection("af", "Migrations"),
        ["Auth:SigningKey"] = "test-demo-signing-key-0123456789abcdef0123456789abcdef",
        ["Auth:HashKey"] = "test-demo-hash-key-0123456789abcdef0123456789abcdef",
        ["Payments:SimulatorWebhookSecret"] = "test-demo-simulator-secret-0123456789abcdef",
        ["Storage:LocalRoot"] = "../../.data/af",
        ["DemoInbox:Key"] = inboxKey,
    };

    [Fact]
    public async Task Demo_inbox_shows_codes_only_with_the_key_and_the_code_signs_in()
    {
        await using var factory = TestProducts.CreateFactory("af", DemoSettings(), "Demo");
        await TestProducts.MigrateAsync(factory);
        await TestProducts.SeedAsync(factory, "af");
        using var client = factory.CreateClient();

        (await client.PostAsJsonAsync("/api/auth/otp/request", new OtpRequest(Ayse), Ct)).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/demo/inbox", Ct)).StatusCode);
        using (var wrong = new HttpRequestMessage(HttpMethod.Get, "/api/demo/inbox"))
        {
            wrong.Headers.Add(AuthEndpoints.DemoKeyHeader, "not-the-key");
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(wrong, Ct)).StatusCode);
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/demo/inbox");
        request.Headers.Add(AuthEndpoints.DemoKeyHeader, InboxKey);
        var response = await client.SendAsync(request, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var inbox = (await response.Content.ReadFromJsonAsync<DemoInboxResponse>(Ct))!;
        var entry = Assert.Single(inbox.Codes, c => c.Contact == Ayse);

        var verify = await client.PostAsJsonAsync("/api/auth/otp/verify", new OtpVerifyRequest(Ayse, entry.Code, "mobile"), Ct);
        Assert.Equal(HttpStatusCode.OK, verify.StatusCode);

        // The development inbox never exists outside Development (D-06).
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/dev/otp?contact={Ayse}", Ct)).StatusCode);
    }

    [Fact]
    public async Task Demo_environment_refuses_to_start_without_an_inbox_key()
    {
        await using var factory = TestProducts.CreateFactory("af", DemoSettings(inboxKey: null), "Demo");

        // Startup validation (ValidateOnStart) stops the host before it serves anything.
        Assert.ThrowsAny<Exception>(() => factory.CreateClient());
    }

    [Fact]
    public async Task Development_has_no_demo_inbox()
    {
        await using var factory = TestProducts.CreateFactory("af");
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/demo/inbox");
        request.Headers.Add(AuthEndpoints.DemoKeyHeader, InboxKey);

        Assert.Equal(HttpStatusCode.NotFound, (await client.SendAsync(request, Ct)).StatusCode);
    }
}
