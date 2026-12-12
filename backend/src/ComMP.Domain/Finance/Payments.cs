using ComMP.Domain.Common;

namespace ComMP.Domain.Finance;

public enum PaymentMethod
{
    Cash = 1,
    Pos = 2,
    BankTransfer = 3,
    Online = 4,
}

public enum AttemptStatus
{
    Created = 1,
    Succeeded = 2,
    Failed = 3,
    Cancelled = 4,
}

/// <summary>
/// A checkout session with a provider. Its status changes only through a verified webhook; a browser
/// returning to the success URL changes nothing (FIN-05).
/// </summary>
public sealed class PaymentAttempt : Entity
{
    private PaymentAttempt() { Provider = Currency = string.Empty; }

    public PaymentAttempt(Guid id, Guid organizationId, Guid obligationId, Guid personId, string provider, decimal amount, string currency, DateTimeOffset createdAtUtc)
        : base(id)
    {
        OrganizationId = organizationId;
        ObligationId = obligationId;
        PersonId = personId;
        Provider = Guard.Required(provider, nameof(Provider), 32);
        Amount = MoneyGuard.Positive(amount, nameof(Amount));
        Currency = MoneyGuard.Currency(currency);
        Status = AttemptStatus.Created;
        CreatedAtUtc = Guard.Utc(createdAtUtc, nameof(createdAtUtc));
    }

    public Guid OrganizationId { get; private set; }

    public Guid ObligationId { get; private set; }

    public Guid PersonId { get; private set; }

    public string Provider { get; private set; }

    public decimal Amount { get; private set; }

    public string Currency { get; private set; }

    public AttemptStatus Status { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset? CompletedAtUtc { get; private set; }

    public string? FailureReason { get; private set; }

    public void Complete(AttemptStatus status, DateTimeOffset nowUtc, string? failureReason = null)
    {
        if (Status != AttemptStatus.Created)
        {
            throw new DomainException("conflict", $"The attempt is already {Status}.");
        }

        Status = status;
        CompletedAtUtc = Guard.Utc(nowUtc, nameof(nowUtc));
        FailureReason = Guard.Optional(failureReason, nameof(FailureReason), 200);
    }
}

public enum TransactionKind
{
    Payment = 1,
    Refund = 2,
}

/// <summary>Money that actually moved: recorded by staff (cash, POS, transfer) or confirmed by a provider webhook.</summary>
public sealed class PaymentTransaction : Entity
{
    private PaymentTransaction() { Currency = string.Empty; }

    public PaymentTransaction(Guid id, Guid organizationId, Guid personId, TransactionKind kind, PaymentMethod method, decimal amount, string currency,
        DateTimeOffset occurredAtUtc, string? provider, string? providerTransactionId, Guid? attemptId, Guid? recordedByPersonId, string? externalReference,
        Guid? refundOfTransactionId = null) : base(id)
    {
        OrganizationId = organizationId;
        PersonId = personId;
        Kind = kind;
        Method = method;
        Amount = MoneyGuard.Positive(amount, nameof(Amount));
        Currency = MoneyGuard.Currency(currency);
        OccurredAtUtc = Guard.Utc(occurredAtUtc, nameof(occurredAtUtc));
        Provider = Guard.Optional(provider, nameof(Provider), 32);
        ProviderTransactionId = Guard.Optional(providerTransactionId, nameof(ProviderTransactionId), 100);
        AttemptId = attemptId;
        RecordedByPersonId = recordedByPersonId;
        ExternalReference = Guard.Optional(externalReference, nameof(ExternalReference), 100);
        RefundOfTransactionId = refundOfTransactionId;
    }

    public Guid OrganizationId { get; private set; }

    public Guid PersonId { get; private set; }

    public TransactionKind Kind { get; private set; }

    public PaymentMethod Method { get; private set; }

    public decimal Amount { get; private set; }

    public string Currency { get; private set; }

    public DateTimeOffset OccurredAtUtc { get; private set; }

    public string? Provider { get; private set; }

    /// <summary>Unique per provider: the second delivery of the same provider transaction is ignored.</summary>
    public string? ProviderTransactionId { get; private set; }

    public Guid? AttemptId { get; private set; }

    public Guid? RecordedByPersonId { get; private set; }

    /// <summary>Receipt number, POS slip or bank reference (FIN-10: no invoice generation in the MVP).</summary>
    public string? ExternalReference { get; private set; }

    public Guid? RefundOfTransactionId { get; private set; }
}

/// <summary>Links a transaction to an obligation (one payment can cover several obligations).</summary>
public sealed class PaymentAllocation : Entity
{
    private PaymentAllocation() { }

    public PaymentAllocation(Guid id, Guid transactionId, Guid obligationId, decimal amount) : base(id)
    {
        TransactionId = transactionId;
        ObligationId = obligationId;
        Amount = MoneyGuard.Positive(amount, nameof(Amount));
    }

    public Guid TransactionId { get; private set; }

    public Guid ObligationId { get; private set; }

    public decimal Amount { get; private set; }
}

/// <summary>
/// Every webhook delivery, valid or not. (Provider, EventId) is unique, which makes processing
/// idempotent: a duplicate or replayed delivery is recorded as such and changes nothing.
/// </summary>
public sealed class WebhookDelivery : Entity
{
    private WebhookDelivery() { Provider = EventId = Outcome = PayloadSha256 = string.Empty; }

    public WebhookDelivery(Guid id, string provider, string eventId, string eventType, DateTimeOffset receivedAtUtc, string outcome, string payloadSha256, string? payload)
        : base(id)
    {
        Provider = Guard.Required(provider, nameof(Provider), 32);
        EventId = Guard.Required(eventId, nameof(EventId), 100);
        EventType = Guard.Optional(eventType, nameof(EventType), 64);
        ReceivedAtUtc = Guard.Utc(receivedAtUtc, nameof(receivedAtUtc));
        Outcome = Guard.Required(outcome, nameof(Outcome), 64);
        PayloadSha256 = Guard.Required(payloadSha256, nameof(PayloadSha256), 64);
        Payload = payload;
    }

    public string Provider { get; private set; }

    public string EventId { get; private set; }

    public string? EventType { get; private set; }

    public DateTimeOffset ReceivedAtUtc { get; private set; }

    /// <summary>processed, duplicate, amount_mismatch, unknown_attempt …</summary>
    public string Outcome { get; private set; }

    public string PayloadSha256 { get; private set; }

    /// <summary>The signed payload (no card data: providers never send it), kept so staff can replay it.</summary>
    public string? Payload { get; private set; }

    public int DuplicateCount { get; private set; }

    public void CountDuplicate() => DuplicateCount++;
}
