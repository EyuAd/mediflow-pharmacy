namespace MediFlow.Domain.Inventory;

public sealed class StockAdjustment
{
    private StockAdjustment() { }

    public StockAdjustment(Guid id, Guid batchId, decimal quantityDelta, string reason, Guid actorUserId, DateTime occurredAtUtc)
    {
        if (id == Guid.Empty || batchId == Guid.Empty || actorUserId == Guid.Empty) throw new ArgumentException("Stock adjustment identity is incomplete.");
        if (quantityDelta == 0) throw new ArgumentOutOfRangeException(nameof(quantityDelta), "Adjustment quantity cannot be zero.");
        var trimmed = reason?.Trim() ?? string.Empty;
        if (trimmed.Length is < 3 or > 1000) throw new ArgumentException("Adjustment reason must contain 3 to 1000 characters.", nameof(reason));
        Id = id;
        BatchId = batchId;
        QuantityDelta = quantityDelta;
        Reason = trimmed;
        ActorUserId = actorUserId;
        OccurredAtUtc = occurredAtUtc.Kind == DateTimeKind.Utc ? occurredAtUtc : occurredAtUtc.ToUniversalTime();
    }

    public Guid Id { get; private set; }
    public Guid BatchId { get; private set; }
    public decimal QuantityDelta { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public Guid ActorUserId { get; private set; }
    public DateTime OccurredAtUtc { get; private set; }
}
