namespace MediFlow.Domain.Sales;

public sealed class SaleItem
{
    private SaleItem() { }

    public SaleItem(Guid id, Guid saleId, Guid medicineId, string medicineNameSnapshot, decimal quantity)
    {
        if (id == Guid.Empty || saleId == Guid.Empty || medicineId == Guid.Empty) throw new ArgumentException("Sale item identity is incomplete.");
        if (string.IsNullOrWhiteSpace(medicineNameSnapshot)) throw new ArgumentException("Medicine name is required.", nameof(medicineNameSnapshot));
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be greater than zero.");
        Id = id;
        SaleId = saleId;
        MedicineId = medicineId;
        MedicineNameSnapshot = medicineNameSnapshot.Trim();
        Quantity = quantity;
    }

    public Guid Id { get; private set; }
    public Guid SaleId { get; private set; }
    public Guid MedicineId { get; private set; }
    public string MedicineNameSnapshot { get; private set; } = string.Empty;
    public decimal Quantity { get; private set; }
    public long LineTotalMinor { get; private set; }

    public void Price(long lineTotalMinor)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(lineTotalMinor);
        LineTotalMinor = lineTotalMinor;
    }
}
