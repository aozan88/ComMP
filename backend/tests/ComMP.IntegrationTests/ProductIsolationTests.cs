using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ComMP.Application.Organization;

namespace ComMP.IntegrationTests;

/// <summary>O-1: no shared identity. A token from one product means nothing to the other.</summary>
public sealed class ProductIsolationTests(AfApi af, BudoxApi budox) : IClassFixture<AfApi>, IClassFixture<BudoxApi>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Af_token_is_rejected_by_budox()
    {
        var afTokens = await af.SignInTokensAsync("ayse@af.example.test", "mobile");
        using var client = budox.Anonymous();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", afTokens.AccessToken);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/me", Ct)).StatusCode);
    }

    [Fact]
    public async Task Each_product_serves_only_its_own_organization()
    {
        using var afClient = af.Anonymous();
        using var budoxClient = budox.Anonymous();

        var afOrg = (await afClient.GetFromJsonAsync<OrganizationStructureDto>("/api/organization", Ct))!;
        var budoxOrg = (await budoxClient.GetFromJsonAsync<OrganizationStructureDto>("/api/organization", Ct))!;

        Assert.Equal("Aktiffelsefe", afOrg.Name);
        Assert.Contains(afOrg.SubOrganizations, s => s.Name == "GEA");
        Assert.Equal("Budox", budoxOrg.Name);
        Assert.Empty(budoxOrg.SubOrganizations);
    }

    [Fact]
    public async Task Af_account_cannot_sign_in_to_budox()
    {
        using var client = budox.Anonymous();
        await client.PostAsJsonAsync("/api/auth/otp/request", new Api.Endpoints.OtpRequest("ayse@af.example.test"), Ct);

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/dev/otp?contact=ayse@af.example.test", Ct)).StatusCode);
    }
}
