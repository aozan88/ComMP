using System.ComponentModel.DataAnnotations;
using ComMP.Domain.Platform;

namespace ComMP.Application.Platform;

/// <summary>
/// Per-product configuration, read from <c>deployments/{product}/appsettings</c>.
/// </summary>
public sealed class ProductOptions : IValidatableObject
{
    public const string SectionName = "Product";

    /// <summary>ComMP.AF or ComMP.Budox.</summary>
    [Required]
    public string ProductId { get; set; } = string.Empty;

    /// <summary>Short key: af or budox. Must match COMMP_PRODUCT.</summary>
    [Required]
    public string Key { get; set; } = string.Empty;

    [Required]
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Name of the theme in packages/ui-tokens.</summary>
    [Required]
    public string Theme { get; set; } = string.Empty;

    /// <summary>IANA time zone used to render local times (storage is UTC).</summary>
    [Required]
    public string TimeZone { get; set; } = string.Empty;

    [Required]
    public string DefaultCulture { get; set; } = string.Empty;

    public string[] SupportedCultures { get; set; } = [];

    public string[] EnabledModules { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!ProductIds.IsKnown(ProductId))
        {
            yield return new ValidationResult(
                $"Product:ProductId '{ProductId}' is not one of: {string.Join(", ", ProductIds.All)}.",
                [nameof(ProductId)]);
        }

        if (!TimeZoneInfo.TryFindSystemTimeZoneById(TimeZone, out _))
        {
            yield return new ValidationResult($"Product:TimeZone '{TimeZone}' is not a known time zone.", [nameof(TimeZone)]);
        }

        if (SupportedCultures.Length > 0 && !SupportedCultures.Contains(DefaultCulture, StringComparer.Ordinal))
        {
            yield return new ValidationResult("Product:DefaultCulture must be one of Product:SupportedCultures.", [nameof(DefaultCulture)]);
        }
    }
}
