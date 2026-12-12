namespace ComMP.Application.Finance;

public sealed record FinancialAccountDto(Guid Id, string Name, string LegalRecipient, string Currency);

public sealed record PurposeDto(Guid Id, string Key, string Name, string Category, Guid? SubOrganizationId, string? SubOrganizationName, FinancialAccountDto Account);

public sealed record DuesPlanDto(Guid Id, Guid PurposeId, string PurposeName, string Name, decimal Amount, string Currency, string Recurrence,
    DateOnly EffectiveFrom, DateOnly? EffectiveTo, Guid? CourseId);

public sealed record SaveDuesPlanRequest(Guid PurposeId, string Name, decimal Amount, string Currency, string Recurrence, DateOnly EffectiveFrom,
    DateOnly? EffectiveTo, Guid? CourseId);

public sealed record ObligationDto(
    Guid Id,
    Guid PersonId,
    string PersonName,
    Guid PurposeId,
    string PurposeName,
    string Category,
    string Description,
    decimal Amount,
    decimal PaidAmount,
    decimal Outstanding,
    string Currency,
    DateOnly DueOn,
    string Status,
    string LegalRecipient);

public sealed record CreateObligationRequest(Guid PersonId, Guid PurposeId, Guid? DuesPlanId, string? Description, decimal? Amount, string? Currency, DateOnly DueOn);

public sealed record ManualPaymentRequest(Guid ObligationId, string Method, decimal Amount, string Currency, DateOnly ReceivedOn, string? ExternalReference);

public sealed record TransactionDto(
    Guid Id,
    Guid PersonId,
    string PersonName,
    string Kind,
    string Method,
    decimal Amount,
    string Currency,
    DateTimeOffset OccurredAtUtc,
    string? Provider,
    string? ProviderTransactionId,
    string? ExternalReference,
    Guid? AttemptId,
    IReadOnlyList<Guid> ObligationIds);

public sealed record RefundRequest(decimal Amount);

/// <summary>Checkout for the signed-in person. IsDemo: show the DEMO ONLY label.</summary>
public sealed record CheckoutDto(Guid AttemptId, Uri CheckoutUrl, string Provider, bool IsDemo, decimal Amount, string Currency);

public sealed record PaymentAttemptDto(Guid Id, Guid ObligationId, string Status, decimal Amount, string Currency, string Provider, bool IsDemo,
    DateTimeOffset CreatedAtUtc, DateTimeOffset? CompletedAtUtc, string ObligationStatus);

public sealed record WebhookDeliveryDto(Guid Id, string Provider, string EventId, string? EventType, DateTimeOffset ReceivedAtUtc, string Outcome, int DuplicateCount);

public sealed record WebhookResult(string Outcome);

/// <summary>Per purpose and currency (amounts never summed across currencies).</summary>
public sealed record FinanceSummaryRow(string PurposeName, string Category, string Currency, decimal Expected, decimal Paid, decimal Outstanding, int OverdueCount);

/// <summary>The read-only payment status on a profile card (D-07): per purpose and currency.</summary>
public sealed record PaymentSummaryLine(string PurposeName, string Currency, decimal Outstanding, int OpenObligations, int OverdueObligations);
