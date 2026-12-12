using NetArchTest.Rules;

namespace ComMP.ArchitectureTests;

/// <summary>Layer rules from DISCUSSION.md D-01: Domain ← Application ← Infrastructure ← Api.</summary>
public sealed class LayerTests
{
    private static readonly System.Reflection.Assembly Domain = typeof(ComMP.Domain.Platform.ProductIds).Assembly;
    private static readonly System.Reflection.Assembly Application = typeof(ComMP.Application.DependencyInjection).Assembly;
    private static readonly System.Reflection.Assembly Infrastructure = typeof(ComMP.Infrastructure.DependencyInjection).Assembly;

    public static TheoryData<string, string[]> Rules => new()
    {
        { "Domain", ["ComMP.Application", "ComMP.Infrastructure", "ComMP.Api", "Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore", "Npgsql"] },
        // D-30: use cases may query EF Core through IAppDbContext, but never a provider or the infrastructure.
        { "Application", ["ComMP.Infrastructure", "ComMP.Api", "Microsoft.EntityFrameworkCore.Infrastructure", "Microsoft.AspNetCore", "Npgsql"] },
        { "Infrastructure", ["ComMP.Api", "Microsoft.AspNetCore"] },
    };

    [Theory]
    [MemberData(nameof(Rules))]
    public void Layer_does_not_depend_on_outer_layers(string layer, string[] forbidden)
    {
        var assembly = layer switch
        {
            "Domain" => Domain,
            "Application" => Application,
            _ => Infrastructure,
        };

        var result = Types.InAssembly(assembly).ShouldNot().HaveDependencyOnAny(forbidden).GetResult();

        Assert.True(result.IsSuccessful, $"{layer} depends on a forbidden layer: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }
}
