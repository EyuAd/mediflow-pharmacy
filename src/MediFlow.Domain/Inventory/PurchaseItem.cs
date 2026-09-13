using MediFlow.Domain.Catalogue;

namespace MediFlow.Domain.Inventory;

public sealed class PurchaseItem
{
    private PurchaseItem() { }

    public PurchaseItem(Guid id, Guid purchaseId, Guid medicineId, Guid batchId, string medicineNameSnapshot, decimal quantity, long unitCostMinor)
    {
        if (id == Guid.Empty || purchaseId == Guid.Empty || medicineId == Guid.Empty || batchId == Guid.Empty) throw new ArgumentException("Purchase item identity is incomplete.");
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity), "Received quantity must be greater than zero.");
        if (unitCostMinor < 0) throw new ArgumentOutOfRangeException(nameof(unitCostMinor), "Unit cost cannot be negative.");
        if (string.IsNullOrWhiteSpace(medicineNameSnapshot)) throw new ArgumentException("Medicine name snapshot is required.", nameof(medicineNameSnapshot));

        Id = id;
        PurchaseId = purchaseId;
        MedicineId = medicineId;
        BatchId = batchId;
        MedicineNameSnapshot = medicineNameSnapshot.Trim();
        Quantity = quantity;
        UnitCostMinor = unitCostMinor;
        LineCostMinor = checked((long)decimal.Round(quantity * unitCostMinor, 0, MidpointRounding.AwayFromZero));
    }

    public Guid Id { get; private set; }
    public Guid PurchaseId { get; private set; }
    public Purchase Purchase { get; private set; } = null!;
    public Guid MedicineId { get; private set; }
    public Medicine Medicine { get; private set; } = null!;
    public Guid BatchId { get; private set; }
    public MedicineBatch Batch { get; private set; } = null!;
    public string MedicineNameSnapshot { get; private set; } = string.Empty;
    public decimal Quantity { get; private set; }
    public long UnitCostMinor { get; private set; }
    public long LineCostMinor { get; private set; }
}
