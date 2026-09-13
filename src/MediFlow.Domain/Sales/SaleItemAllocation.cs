namespace MediFlow.Domain.Sales;

public sealed class SaleItemAllocation
{
    private SaleItemAllocation() { }

    public SaleItemAllocation(Guid id, Guid saleItemId, Guid batchId, decimal quantity, long unitPriceMinor, long unitCostMinor)
    {
        if (id == Guid.Empty || saleItemId == Guid.Empty || batchId == Guid.Empty) throw new ArgumentException("Allocation identity is incomplete.");
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        if (unitPriceMinor < 0 || unitCostMinor < 0) throw new ArgumentOutOfRangeException(nameof(unitPriceMinor));
        Id = id;
        SaleItemId = saleItemId;
        BatchId = batchId;
        Quantity = quantity;
        UnitPriceMinor = unitPriceMinor;
        UnitCostMinor = unitCostMinor;
        LineTotalMinor = checked((long)decimal.Round(quantity * unitPriceMinor, 0, MidpointRounding.AwayFromZero));
    }

    public Guid Id { get; private set; }
    public Guid SaleItemId { get; private set; }
    public Guid BatchId { get; private set; }
    public decimal Quantity { get; private set; }
    public long UnitPriceMinor { get; private set; }
    public long UnitCostMinor { get; private set; }
    public long LineTotalMinor { get; private set; }
}
