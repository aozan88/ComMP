using System.ComponentModel.DataAnnotations;
using ComMP.Api.Configuration;
using ComMP.Application.Platform;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace ComMP.UnitTests;

/// <summary>Owner decision O-1: the AF and Budox profiles share nothing but code.</summary>
public sealed class DeploymentConfigurationTests
{
    private static readonly string Root = ProductConfiguration.ResolveDeploymentsDir(null, AppContext.BaseDirectory);

    private static IConfiguration Load(string product, string environment = "Development") =>
        new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(Root, product, "appsettings", "appsettings.json"))
            .AddJsonFile(Path.Combine(Root, product, "appsettings", $"appsettings.{environment}.json"), optional: true)
            .Build();

    [Theory]
    [InlineData("af", "ComMP.AF")]
    [InlineData("budox", "ComMP.Budox")]
    public void Each_profile_is_valid_and_names_its_own_product(string key, string productId)
    {
        var options = Load(key).GetSection(ProductOptions.SectionName).Get<ProductOptions>()!;
        var results = new List<ValidationResult>();

        Assert.True(Validator.TryValidateObject(options, new ValidationContext(options), results, true), string.Join("; ", results));
        Assert.Equal(key, options.Key);
        Assert.Equal(productId, options.ProductId);
    }

    [Fact]
    public void Profiles_use_different_database_instances_roles_and_databases()
    {
        var af = Load("af");
        var budox = Load("budox");

        Assert.NotEqual(af["Database:RuntimeRole"], budox["Database:RuntimeRole"]);
        foreach (var name in new[] { "Default", "Migrations" })
        {
            var a = new NpgsqlConnectionStringBuilder(af.GetConnectionString(name));
            var b = new NpgsqlConnectionStringBuilder(budox.GetConnectionString(name));
            Assert.NotEqual(a.Port, b.Port);
            Assert.NotEqual(a.Database, b.Database);
            Assert.NotEqual(a.Username, b.Username);
        }

        Assert.NotEqual(af.GetConnectionString("Default"), af.GetConnectionString("Migrations"));
    }

    [Theory]
    [InlineData("af")]
    [InlineData("budox")]
    public void Base_profile_holds_no_connection_strings_or_passwords(string key)
    {
        var text = File.ReadAllText(Path.Combine(Root, key, "appsettings", "appsettings.json"));
        Assert.DoesNotContain("Password", text, StringComparison.OrdinalIgnoreCase);
        Assert.Null(Load(key, "Production").GetConnectionString("Default"));
    }
}
