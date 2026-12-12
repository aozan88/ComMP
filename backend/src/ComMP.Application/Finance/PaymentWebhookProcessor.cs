using System.Security.Cryptography;
using System.Text;
using ComMP.Application.Audit;
using ComMP.Application.Common;
using ComMP.Domain.Finance;
using Microsoft.EntityFrameworkCore;

namespace ComMP.Application.Finance;

/// <summary>
/// The only path that marks money as received online (FIN-05). Verifies the signature, records the
/// delivery, and applies it once: a duplicate or replayed delivery (same provider event id) or a
/// second event for the same provider transaction changes nothing.
/// </summary>
public sealed class PaymentWebhookProcessor(IAppDbContext db, IEnumerable<IPaymentProvider> providers, AuditLog audit, TimeProvider clock)
{
    public async Task<WebhookResult> ProcessAsync(string providerName, string rawBody, string? signatureHeader, CancellationToken ct)
    {
        var provider = providers.SingleOrDefault(p => p.Name == providerName) ?? throw new NotFoundException("Payment provider");
        var now = clock.GetUtcNow();
        var evt = provider.VerifyAndParse(rawBody, signatureHeader, now) ?? throw new AuthenticationFailedException("Invalid webhook signature.");

        var existing = await db.WebhookDeliveries.SingleOrDefaultAsync(d => d.Provider == providerName && d.EventId == evt.EventId, ct).ConfigureAwait(false);
        if (existing is not null)
        {
            existing.CountDuplicate();
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
            return new WebhookResult("duplicate");
        }

        var outcome = await ApplyAsync(providerName, evt, now, ct).ConfigureAwait(false);
        var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(rawBody)));
        db.WebhookDeliveries.Add(new WebhookDelivery(Guid.CreateVersion7(), providerName, evt.EventId, evt.Type, now, outcome, hash, rawBody));
        try
        {
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
        }
        catch (DbUpdateException)
        {
            // A concurrent delivery of the same event won the unique (provider, event_id) race: nothing of ours is kept.
            foreach (var entry in db.ChangeTracker.Entries().ToList())
            {
                entry.State = EntityState.Detached;
            }

            return new WebhookResult("duplicate");
        }

        return new WebhookResult(outcome);
    }

    private async Task<string> ApplyAsync(string providerName, ProviderWebhookEvent evt, DateTimeOffset now, CancellationToken ct)
    {
        var attempt = await db.PaymentAttempts.SingleOrDefaultAsync(a => a.Id == evt.AttemptId && a.Provider == providerName, ct).ConfigureAwait(false);
        if (attempt is null)
        {
            return "unknown_attempt";
        }

        switch (evt.Type)
        {
            case WebhookEventTypes.PaymentSucceeded:
                if (attempt.Status != AttemptStatus.Created)
                {
                    return "attempt_already_completed";
                }

                if (evt.Amount != attempt.Amount || evt.Currency != attempt.Currency)
                {
                    return "amount_mismatch";
                }

                if (string.IsNullOrWhiteSpace(evt.ProviderTransactionId))
                {
                    return "missing_transaction_id";
                }

                if (await db.PaymentTransactions.AnyAsync(t => t.Provider == providerName && t.ProviderTransactionId == evt.ProviderTransactionId, ct)
                    .ConfigureAwait(false))
                {
                    return "duplicate_transaction";
                }

                var obligation = await db.Obligations.SingleAsync(o => o.Id == attempt.ObligationId, ct).ConfigureAwait(false);
                attempt.Complete(AttemptStatus.Succeeded, now);
                var tx = new PaymentTransaction(Guid.CreateVersion7(), attempt.OrganizationId, attempt.PersonId, TransactionKind.Payment, PaymentMethod.Online,
                    evt.Amount, evt.Currency, evt.OccurredAtUtc, providerName, evt.ProviderTransactionId, attempt.Id, null, null);
                db.PaymentTransactions.Add(tx);
                var applied = obligation.ExemptedAtUtc is null && obligation.Outstanding > 0
                    ? obligation.Allocate(evt.Amount, evt.Currency)
                    : 0m;
                if (applied > 0)
                {
                    db.PaymentAllocations.Add(new PaymentAllocation(Guid.CreateVersion7(), tx.Id, obligation.Id, applied));
                }

                await audit.RecordAsync("finance.payment.confirmed", "Obligation", obligation.Id, $"transaction={tx.Id} provider={providerName}", ct,
                    actorPersonId: attempt.PersonId).ConfigureAwait(false);
                return applied == evt.Amount ? "processed" : "processed_overpayment";

            case WebhookEventTypes.PaymentFailed or WebhookEventTypes.PaymentCancelled:
                if (attempt.Status != AttemptStatus.Created)
                {
                    return "attempt_already_completed";
                }

                attempt.Complete(evt.Type == WebhookEventTypes.PaymentFailed ? AttemptStatus.Failed : AttemptStatus.Cancelled, now, evt.FailureReason);
                return "processed";

            case WebhookEventTypes.PaymentRefunded:
                var original = await db.PaymentTransactions.SingleOrDefaultAsync(t => t.AttemptId == attempt.Id && t.Kind == TransactionKind.Payment, ct)
                    .ConfigureAwait(false);
                if (original is null)
                {
                    return "refund_without_payment";
                }

                if (string.IsNullOrWhiteSpace(evt.ProviderTransactionId)
                    || await db.PaymentTransactions.AnyAsync(t => t.Provider == providerName && t.ProviderTransactionId == evt.ProviderTransactionId, ct)
                        .ConfigureAwait(false))
                {
                    return "duplicate_transaction";
                }

                var allocation = await db.PaymentAllocations.FirstAsync(a => a.TransactionId == original.Id, ct).ConfigureAwait(false);
                var refunded = await db.Obligations.SingleAsync(o => o.Id == allocation.ObligationId, ct).ConfigureAwait(false);
                refunded.Refund(evt.Amount);
                var refund = new PaymentTransaction(Guid.CreateVersion7(), attempt.OrganizationId, attempt.PersonId, TransactionKind.Refund, PaymentMethod.Online,
                    evt.Amount, evt.Currency, evt.OccurredAtUtc, providerName, evt.ProviderTransactionId, attempt.Id, null, null, original.Id);
                db.PaymentTransactions.Add(refund);
                db.PaymentAllocations.Add(new PaymentAllocation(Guid.CreateVersion7(), refund.Id, refunded.Id, evt.Amount));
                await audit.RecordAsync("finance.refund.confirmed", "Obligation", refunded.Id, $"transaction={refund.Id}", ct).ConfigureAwait(false);
                return "processed";

            default:
                return "ignored_type";
        }
    }
}
