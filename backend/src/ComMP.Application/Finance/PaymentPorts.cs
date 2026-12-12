namespace ComMP.Application.Finance;

/// <summary>A verified provider notification, already checked for signature and freshness.</summary>
public sealed record ProviderWebhookEvent(
    string EventId,
    string Type,
    Guid AttemptId,
    string? ProviderTransactionId,
    decimal Amount,
    string Currency,
    DateTimeOffset OccurredAtUtc,
    string? FailureReason);

public static class WebhookEventTypes
{
    public const string PaymentSucceeded = "payment.succeeded";
    public const string PaymentFailed = "payment.failed";
    public const string PaymentCancelled = "payment.cancelled";
    public const string PaymentRefunded = "payment.refunded";
}

/// <summary>
/// The payment provider seam (D-09). The simulator and real adapters (PayTR, Stripe) implement it;
/// signature, idempotency and allocation code is shared.
/// </summary>
public interface IPaymentProvider
{
    string Name { get; }

    /// <summary>True for the simulator: clients must label it DEMO ONLY.</summary>
    bool IsDemo { get; }

    /// <summary>Hosted checkout URL for an attempt. No card data ever reaches ComMP.</summary>
    Uri CheckoutUrl(Guid attemptId);

    /// <summary>Verifies signature and timestamp of a raw webhook body; null means "reject".</summary>
    ProviderWebhookEvent? VerifyAndParse(string rawBody, string? signatureHeader, DateTimeOffset nowUtc);
}
