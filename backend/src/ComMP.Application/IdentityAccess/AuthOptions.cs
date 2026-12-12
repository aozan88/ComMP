using System.ComponentModel.DataAnnotations;

namespace ComMP.Application.IdentityAccess;

public sealed class AuthOptions
{
    public const string SectionName = "Auth";

    /// <summary>JWT issuer; one per product, e.g. commp-af.</summary>
    [Required]
    public string Issuer { get; set; } = string.Empty;

    /// <summary>HMAC-SHA256 key for access tokens (≥ 32 bytes). From the environment or user secrets outside Development.</summary>
    [Required]
    [MinLength(32)]
    public string SigningKey { get; set; } = string.Empty;

    /// <summary>Key for hashing OTPs, contacts and refresh tokens (≥ 32 bytes).</summary>
    [Required]
    [MinLength(32)]
    public string HashKey { get; set; } = string.Empty;

    [Range(1, 60)]
    public int AccessTokenMinutes { get; set; } = 10;

    [Range(1, 90)]
    public int RefreshTokenDays { get; set; } = 30;

    [Range(1, 30)]
    public int OtpMinutes { get; set; } = 10;

    /// <summary>Codes one contact may request per 15 minutes.</summary>
    [Range(1, 10_000)]
    public int OtpRequestsPer15Minutes { get; set; } = 5;
}
