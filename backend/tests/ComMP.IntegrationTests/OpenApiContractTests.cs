using System.Text.Json;
using System.Text.Json.Nodes;

namespace ComMP.IntegrationTests;

/// <summary>
/// packages/api-client/openapi.json is the contract the web and mobile clients are generated from.
/// Set COMMP_UPDATE_OPENAPI=1 to rewrite it after an API change, then run `pnpm --filter @commp/api-client generate`.
/// </summary>
public sealed class OpenApiContractTests
{
    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };

    [Fact]
    public async Task Committed_openapi_document_matches_the_api()
    {
        await using var factory = TestProducts.CreateFactory("af");
        using var client = factory.CreateClient();

        var live = JsonNode.Parse(await client.GetStringAsync("/openapi/v1.json", TestContext.Current.CancellationToken))!.AsObject();
        live.Remove("servers"); // depends on the host; the clients set their own base URL
        var liveText = live.ToJsonString(Indented).ReplaceLineEndings("\n") + "\n";

        var path = Path.Combine(TestProducts.RepoRoot, "packages", "api-client", "openapi.json");
        if (Environment.GetEnvironmentVariable("COMMP_UPDATE_OPENAPI") == "1")
        {
            await File.WriteAllTextAsync(path, liveText, TestContext.Current.CancellationToken);
        }

        var committed = File.Exists(path) ? (await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken)).ReplaceLineEndings("\n") : "";
        Assert.True(committed == liveText, "packages/api-client/openapi.json is out of date. Run the tests with COMMP_UPDATE_OPENAPI=1.");
    }
}
