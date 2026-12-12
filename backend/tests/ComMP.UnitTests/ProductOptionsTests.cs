using System.ComponentModel.DataAnnotations;
using ComMP.Application.Platform;

namespace ComMP.UnitTests;

public sealed class ProductOptionsTests
{
    private static ProductOptions Valid() => new()
    {
        ProductId = "ComMP.AF",
        Key = "af",
        DisplayName = "ComMP-AF",
        Theme = "af",
        TimeZone = "Europe/Istanbul",
        DefaultCulture = "tr",
        SupportedCultures = ["tr"],
    };

    private static List<ValidationResult> Validate(ProductOptions options)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(options, new ValidationContext(options), results, validateAllProperties: true);
        return results;
    }

    [Fact]
    public void Valid_options_pass() => Assert.Empty(Validate(Valid()));

    [Theory]
    [InlineData("ComMP.Other")]
    [InlineData("comMP.af")]
    public void Unknown_product_id_is_rejected(string productId)
    {
        var options = Valid();
        options.ProductId = productId;
        Assert.Contains(Validate(options), r => r.MemberNames.Contains(nameof(ProductOptions.ProductId)));
    }

    [Fact]
    public void Unknown_time_zone_is_rejected()
    {
        var options = Valid();
        options.TimeZone = "Mars/Olympus";
        Assert.Contains(Validate(options), r => r.MemberNames.Contains(nameof(ProductOptions.TimeZone)));
    }

    [Fact]
    public void Default_culture_must_be_supported()
    {
        var options = Valid();
        options.DefaultCulture = "de";
        Assert.Contains(Validate(options), r => r.MemberNames.Contains(nameof(ProductOptions.DefaultCulture)));
    }
}
