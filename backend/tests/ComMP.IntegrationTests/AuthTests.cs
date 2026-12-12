using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ComMP.Api.Endpoints;
using ComMP.Application.IdentityAccess;

namespace ComMP.IntegrationTests;

/// <summary>OTP sign-in and refresh-token rotation (D-06 safeguards).</summary>
public sealed class AuthTests(AfApi api) : IClassFixture<AfApi>
{
    private const string Ayse = "ayse@af.example.test";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Signed_in_member_reads_own_profile()
    {
        using var client = await api.SignInAsync(Ayse);
        var me = await client.GetFromJsonAsync<MeDto>("/api/me", Ct);

        Assert.NotNull(me);
        Assert.Equal("Ayşe", me.GivenName);
        Assert.Contains(me.Relationships, r => r.Type == "Member" && r.SubOrganizationId == null && r.DefaultBranchName == "Eskişehir");
        Assert.Contains(me.Relationships, r => r.Type == "Volunteer" && r.UnitName == "GEA");
        Assert.Empty(me.Roles);
        Assert.NotNull(me.ActiveBranchId);
    }

    [Fact]
    public async Task Me_requires_a_token()
    {
        using var client = api.Anonymous();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/me", Ct)).StatusCode);
    }

    [Fact]
    public async Task Wrong_code_is_rejected_and_a_used_code_cannot_be_reused()
    {
        using var client = api.Anonymous();
        (await client.PostAsJsonAsync("/api/auth/otp/request", new OtpRequest(Ayse), Ct)).EnsureSuccessStatusCode();
        var code = (await client.GetFromJsonAsync<DevOtpResponse>($"/api/dev/otp?contact={Ayse}", Ct))!.Code;
        var wrong = code == "000000" ? "111111" : "000000";

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/otp/verify", new OtpVerifyRequest(Ayse, wrong, "mobile"), Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/auth/otp/verify", new OtpVerifyRequest(Ayse, code, "mobile"), Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/otp/verify", new OtpVerifyRequest(Ayse, code, "mobile"), Ct)).StatusCode);
    }

    [Fact]
    public async Task Too_many_wrong_codes_close_the_challenge()
    {
        using var client = api.Anonymous();
        (await client.PostAsJsonAsync("/api/auth/otp/request", new OtpRequest(Ayse), Ct)).EnsureSuccessStatusCode();
        var code = (await client.GetFromJsonAsync<DevOtpResponse>($"/api/dev/otp?contact={Ayse}", Ct))!.Code;
        var wrong = code == "000000" ? "111111" : "000000";
        for (var i = 0; i < 5; i++)
        {
            await client.PostAsJsonAsync("/api/auth/otp/verify", new OtpVerifyRequest(Ayse, wrong, "mobile"), Ct);
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/otp/verify", new OtpVerifyRequest(Ayse, code, "mobile"), Ct)).StatusCode);
    }

    [Fact]
    public async Task Unknown_contact_gets_the_same_answer_and_no_code()
    {
        using var client = api.Anonymous();
        var unknown = $"nobody-{Guid.NewGuid():N}@af.example.test";

        var response = await client.PostAsJsonAsync("/api/auth/otp/request", new OtpRequest(unknown), Ct);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/dev/otp?contact={unknown}", Ct)).StatusCode);
    }

    [Fact]
    public async Task Refresh_rotates_and_reuse_revokes_the_session()
    {
        var first = await api.SignInTokensAsync(Ayse, "mobile");
        using var client = api.Anonymous();

        var rotated = await client.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(first.RefreshToken, "mobile"), Ct);
        Assert.Equal(HttpStatusCode.OK, rotated.StatusCode);
        var second = (await rotated.Content.ReadFromJsonAsync<TokenResponse>(Ct))!;
        Assert.NotEqual(first.RefreshToken, second.RefreshToken);

        // Replaying the first token is treated as theft: it fails and the newer token stops working too.
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(first.RefreshToken, "mobile"), Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(second.RefreshToken, "mobile"), Ct)).StatusCode);
    }

    [Fact]
    public async Task Logout_revokes_the_refresh_token()
    {
        var tokens = await api.SignInTokensAsync(Ayse, "mobile");
        using var client = api.Anonymous();

        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync("/api/auth/logout", new RefreshRequest(tokens.RefreshToken, "mobile"), Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(tokens.RefreshToken, "mobile"), Ct)).StatusCode);
    }

    [Fact]
    public async Task Web_gets_refresh_token_only_as_http_only_cookie_and_needs_the_client_header()
    {
        using var client = api.Anonymous();
        (await client.PostAsJsonAsync("/api/auth/otp/request", new OtpRequest(Ayse), Ct)).EnsureSuccessStatusCode();
        var code = (await client.GetFromJsonAsync<DevOtpResponse>($"/api/dev/otp?contact={Ayse}", Ct))!.Code;

        var verify = await client.PostAsJsonAsync("/api/auth/otp/verify", new OtpVerifyRequest(Ayse, code, "web"), Ct);
        var body = (await verify.Content.ReadFromJsonAsync<TokenResponse>(Ct))!;
        var cookie = verify.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith(AuthEndpoints.RefreshCookie, StringComparison.Ordinal));

        Assert.Null(body.RefreshToken);
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);

        var cookieValue = cookie.Split(';')[0];
        using var withoutHeader = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh") { Content = JsonContent.Create(new RefreshRequest(null, "web")) };
        withoutHeader.Headers.Add("Cookie", cookieValue);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(withoutHeader, Ct)).StatusCode);

        using var withHeader = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh") { Content = JsonContent.Create(new RefreshRequest(null, "web")) };
        withHeader.Headers.Add("Cookie", cookieValue);
        withHeader.Headers.Add(AuthEndpoints.ClientHeader, "web");
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(withHeader, Ct)).StatusCode);
    }

    [Fact]
    public async Task Tampered_token_is_rejected()
    {
        var tokens = await api.SignInTokensAsync(Ayse, "mobile");
        using var client = api.Anonymous();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.AccessToken[..^4] + "abcd");

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/me", Ct)).StatusCode);
    }
}
