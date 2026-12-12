namespace ComMP.Application.Platform;

/// <summary>Public status of this product's API, used by the web and mobile shells.</summary>
/// <param name="ProductId">ComMP.AF or ComMP.Budox.</param>
/// <param name="ProductKey">af or budox.</param>
/// <param name="DisplayName">Product name shown in the shells.</param>
/// <param name="Theme">Theme name in packages/ui-tokens.</param>
/// <param name="Status">Healthy when the database is reachable and belongs to this product.</param>
/// <param name="Database">Healthy, Unreachable, NotMigrated or ProductMismatch.</param>
/// <param name="Environment">ASP.NET Core environment name.</param>
/// <param name="Version">API build version.</param>
/// <param name="ServerTimeUtc">Server time in UTC.</param>
public sealed record SystemStatus(
    string ProductId,
    string ProductKey,
    string DisplayName,
    string Theme,
    string Status,
    string Database,
    string Environment,
    string Version,
    DateTimeOffset ServerTimeUtc);
