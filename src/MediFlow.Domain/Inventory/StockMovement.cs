namespace MediFlow.Domain.Inventory;

public sealed class StockMovement
{
    private StockMovement() { }

    public StockMovement(Guid id, Guid batchId, decimal quantityDelta, string movementType, string referenceType, Guid referenceId, Guid actorUserId, DateTime occurredAtUtc)
    {
        if (id == Guid.Empty || batchId == Guid.Empty || referenceId == Guid.Empty || actorUserId == Guid.Empty) throw new ArgumentException("Stock movement identity is incomplete.");
        if (quantityDelta == 0) throw new ArgumentOutOfRangeException(nameof(quantityDelta), "Stock movement quantity cannot be zero.");
        Id = id;
        BatchId = batchId;
        QuantityDelta = quantityDelta;
        MovementType = Required(movementType, 40);
        ReferenceType = Required(referenceType, 80);
        ReferenceId = referenceId;
        ActorUserId = actorUserId;
        OccurredAtUtc = occurredAtUtc.Kind == DateTimeKind.Utc ? occurredAtUtc : occurredAtUtc.ToUniversalTime();
    }

    public Guid Id { get; private set; }
    public Guid BatchId { get; private set; }
    public MedicineBatch Batch { get; private set; } = null!;
    public decimal QuantityDelta { get; private set; }
    public string MovementType { get; private set; } = string.Empty;
    public string ReferenceType { get; private set; } = string.Empty;
    public Guid ReferenceId { get; private set; }
    public Guid ActorUserId { get; private set; }
    public DateTime OccurredAtUtc { get; private set; }

    private static string Required(string value, int maximum)
    {
        var trimmed = value?.Trim() ?? string.Empty;
        if (trimmed.Length is < 1 || trimmed.Length > maximum) throw new ArgumentException("Stock movement description is invalid.");
        return trimmed;
    }
}
