using ComMP.Domain.Common;

namespace ComMP.Domain.Audit;

/// <summary>
/// An append-only record of a sensitive action. Holds identifiers and a short, non-sensitive
/// summary only: never OTPs, secrets, payment details or note contents.
/// </summary>
public sealed class AuditEvent : Entity
{
    private AuditEvent() { Action = EntityType = string.Empty; }

    public AuditEvent(
        DateTimeOffset occurredAtUtc,
        Guid? actorPersonId,
        string action,
        string entityType,
        Guid? entityId,
        Guid? activeBranchId,
        string? summary,
        string? correlationId)
    {
        OccurredAtUtc = Guard.Utc(occurredAtUtc, nameof(occurredAtUtc));
        ActorPersonId = actorPersonId;
        Action = Guard.Required(action, nameof(Action), 100);
        EntityType = Guard.Required(entityType, nameof(EntityType), 100);
        EntityId = entityId;
        ActiveBranchId = activeBranchId;
        Summary = Guard.Optional(summary, nameof(Summary), 500);
        CorrelationId = Guard.Optional(correlationId, nameof(CorrelationId), 64);
    }

    public DateTimeOffset OccurredAtUtc { get; private set; }

    public Guid? ActorPersonId { get; private set; }

    /// <summary>For example role.granted, context.switched, auth.signed_in.</summary>
    public string Action { get; private set; }

    public string EntityType { get; private set; }

    public Guid? EntityId { get; private set; }

    /// <summary>The actor's active branch when acting (ARCHITECTURE §5).</summary>
    public Guid? ActiveBranchId { get; private set; }

    public string? Summary { get; private set; }

    public string? CorrelationId { get; private set; }
}
