using System.ComponentModel.DataAnnotations;

namespace ComMP.Infrastructure.Payments;

public sealed class PaymentOptions
{
    public const string SectionName = "Payments";

    /// <summary>"simulated" in Demo-1 (D-09). Real adapters (paytr, stripe) arrive with merchant credentials.</summary>
    [Required]
    public string Provider { get; set; } = "simulated";

    /// <summary>Public base URL of this product's API, used for hosted checkout links.</summary>
    [Required]
    public string PublicBaseUrl { get; set; } = "http://localhost:5080";

    /// <summary>HMAC key for simulator webhooks. Outside Development it must come from a secret store.</summary>
    public string SimulatorWebhookSecret { get; set; } = string.Empty;

    /// <summary>Maximum age of a webhook signature timestamp (replay protection).</summary>
    [Range(30, 3600)]
    public int SignatureToleranceSeconds { get; set; } = 300;
}
