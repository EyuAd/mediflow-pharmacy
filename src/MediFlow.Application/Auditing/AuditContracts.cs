namespace MediFlow.Application.Auditing;

public sealed record AuditEntrySummary(Guid Id, Guid? ActorUserId, string ActorName, string Action, string EntityType, string EntityId, string? Reason, DateTime OccurredAtUtc);
