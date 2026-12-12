using System.Globalization;
using System.Text.Json;
using ComMP.Application.Common;
using ComMP.Domain.Common;
using ComMP.Domain.Finance;
using Microsoft.EntityFrameworkCore;

namespace ComMP.Application.Finance;

/// <summary>Signs simulator webhooks. Implemented only by the simulator; real providers sign their own.</summary>
public interface ISimulatorSigner
{
    string Sign(string body, DateTimeOffset nowUtc);
}

/// <summary>
/// DEMO ONLY (D-09): plays the role of the external provider. It never changes the ledger itself; it
/// builds the signed webhook the provider would send and hands it to <see cref="PaymentWebhookProcessor"/>,
/// the same code path a real provider's webhook takes.
/// </summary>
public sealed class SimulatorDriver(IAppDbContext db, ISimulatorSigner signer, PaymentWebhookProcessor processor, TimeProvider clock)
{
    public const string ProviderName = "simulated";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<PaymentAttempt> AttemptAsync(Guid attemptId, CancellationToken ct) =>
        await db.PaymentAttempts.AsNoTracking().SingleOrDefaultAsync(a => a.Id == attemptId && a.Provider == ProviderName, ct).ConfigureAwait(false)
            ?? throw new NotFoundException("Payment attempt");

    /// <summary>The "customer" finishes the hosted checkout: pay, fail or cancel.</summary>
    public async Task<WebhookResult> CompleteCheckoutAsync(Guid attemptId, string outcome, CancellationToken ct)
    {
        var attempt = await AttemptAsync(attemptId, ct).ConfigureAwait(false);
        var type = outcome switch
        {
            "pay" => WebhookEventTypes.PaymentSucceeded,
            "fail" => WebhookEventTypes.PaymentFailed,
            "cancel" => WebhookEventTypes.PaymentCancelled,
            _ => throw new DomainException("validation", "Unknown simulator outcome."),
        };
        var txId = type == WebhookEventTypes.PaymentSucceeded ? $"sim_tx_{attempt.Id:N}" : null;
        return await SendAsync(type, attempt, txId, attempt.Amount, outcome == "fail" ? "card_declined (simulated)" : null, ct).ConfigureAwait(false);
    }

    /// <summary>Staff asks the "provider" to refund an online payment; the ledger changes when the refund webhook is processed.</summary>
    public async Task<WebhookResult> RefundAsync(Guid attemptId, decimal amount, CancellationToken ct)
    {
        var attempt = await AttemptAsync(attemptId, ct).ConfigureAwait(false);
        return await SendAsync(WebhookEventTypes.PaymentRefunded, attempt, $"sim_rf_{Guid.CreateVersion7():N}", amount, null, ct).ConfigureAwait(false);
    }

    /// <summary>Redelivers a stored webhook, as providers do on retries. It must be recognised as a duplicate.</summary>
    public async Task<WebhookResult> ReplayAsync(Guid deliveryId, CancellationToken ct)
    {
        var delivery = await db.WebhookDeliveries.AsNoTracking().SingleOrDefaultAsync(d => d.Id == deliveryId && d.Provider == ProviderName, ct).ConfigureAwait(false)
            ?? throw new NotFoundException("Webhook delivery");
        var body = delivery.Payload ?? throw new DomainException("conflict", "No payload stored for this delivery.");
        return await processor.ProcessAsync(ProviderName, body, signer.Sign(body, clock.GetUtcNow()), ct).ConfigureAwait(false);
    }

    private async Task<WebhookResult> SendAsync(string type, PaymentAttempt attempt, string? txId, decimal amount, string? failure, CancellationToken ct)
    {
        var body = JsonSerializer.Serialize(new
        {
            id = $"sim_evt_{Guid.CreateVersion7():N}",
            type,
            attemptId = attempt.Id,
            providerTransactionId = txId,
            amount = amount.ToString(CultureInfo.InvariantCulture),
            currency = attempt.Currency,
            occurredAt = clock.GetUtcNow(),
            failureReason = failure,
        }, Json);
        return await processor.ProcessAsync(ProviderName, body, signer.Sign(body, clock.GetUtcNow()), ct).ConfigureAwait(false);
    }
}
