using System.ComponentModel.DataAnnotations;

namespace ComMP.Infrastructure.Persistence;

/// <summary>
/// Connection settings. <c>ConnectionStrings:Default</c> is the runtime role
/// (data privileges only); <c>ConnectionStrings:Migrations</c> is the owner role
/// that applies schema changes. Both come from the environment or user secrets.
/// </summary>
public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    /// <summary>PostgreSQL role the API runs as; receives data (not DDL) privileges.</summary>
    [Required]
    [RegularExpression("^[a-z_][a-z0-9_]{0,62}$")]
    public string RuntimeRole { get; set; } = string.Empty;
}
