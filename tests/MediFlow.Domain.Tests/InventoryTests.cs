using MediFlow.Domain.Inventory;

namespace MediFlow.Domain.Tests;

public sealed class InventoryTests
{
    [Fact]
    public void PurchaseItemCalculatesMoneyInMinorUnits()
    {
        var item = new PurchaseItem(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Amoxicillin 500 mg", 2.5m, 1_250);

        Assert.Equal(3_125, item.LineCostMinor);
    }

    [Fact]
    public void StockMovementRejectsZeroQuantity()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new StockMovement(
            Guid.NewGuid(), Guid.NewGuid(), 0, "PurchaseReceipt", "PurchaseItem",
            Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow));
    }

    [Fact]
    public void SupplierNormalizesNameForDuplicateDetection()
    {
        var supplier = new Supplier(Guid.NewGuid(), "  Addis Pharma  ", null, null, DateTime.UtcNow);

        Assert.Equal("ADDIS PHARMA", supplier.NormalizedName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("no")]
    public void StockAdjustmentRequiresMeaningfulReason(string reason)
    {
        Assert.Throws<ArgumentException>(() => new StockAdjustment(
            Guid.NewGuid(), Guid.NewGuid(), -1, reason, Guid.NewGuid(), DateTime.UtcNow));
    }
}
