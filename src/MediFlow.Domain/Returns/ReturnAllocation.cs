namespace MediFlow.Domain.Returns;

public sealed class ReturnAllocation
{
    private ReturnAllocation() { }
    public ReturnAllocation(Guid id, Guid returnItemId, Guid batchId, decimal quantity)
    {
        if (id == Guid.Empty || returnItemId == Guid.Empty || batchId == Guid.Empty) throw new ArgumentException("Return allocation identity is incomplete.");
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        Id = id; ReturnItemId = returnItemId; BatchId = batchId; Quantity = quantity;
    }
    public Guid Id { get; private set; }
    public Guid ReturnItemId { get; private set; }
    public Guid BatchId { get; private set; }
    public decimal Quantity { get; private set; }
}
