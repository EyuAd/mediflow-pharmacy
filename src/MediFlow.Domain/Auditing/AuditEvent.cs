namespace MediFlow.Domain.Auditing;

public sealed class AuditEvent
{
    private AuditEvent()
    {
    }

    public AuditEvent(Guid id, Guid? actorUserId, string action, string entityType, string entityId, string? reason, DateTime occurredAtUtc)
    {
        Id = id;
        ActorUserId = actorUserId;
        Action = action;
        EntityType = entityType;
        EntityId = entityId;
        Reason = reason;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid Id { get; private set; }

    public Guid? ActorUserId { get; private set; }

    public string Action { get; private set; } = string.Empty;

    public string EntityType { get; private set; } = string.Empty;

    public string EntityId { get; private set; } = string.Empty;

    public string? Reason { get; private set; }

    public DateTime OccurredAtUtc { get; private set; }
}

