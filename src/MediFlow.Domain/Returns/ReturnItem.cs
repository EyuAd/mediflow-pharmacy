namespace MediFlow.Domain.Returns;

public sealed class ReturnItem
{
    private ReturnItem() { }
    public ReturnItem(Guid id, Guid returnId, Guid saleItemId, decimal quantity, long refundMinor)
    {
        if (id == Guid.Empty || returnId == Guid.Empty || saleItemId == Guid.Empty) throw new ArgumentException("Return item identity is incomplete.");
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity); ArgumentOutOfRangeException.ThrowIfNegativeOrZero(refundMinor);
        Id = id; ReturnId = returnId; SaleItemId = saleItemId; Quantity = quantity; RefundMinor = refundMinor;
    }
    public Guid Id { get; private set; }
    public Guid ReturnId { get; private set; }
    public Guid SaleItemId { get; private set; }
    public decimal Quantity { get; private set; }
    public long RefundMinor { get; private set; }
}
