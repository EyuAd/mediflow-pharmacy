using MediFlow.Domain.Catalogue;

namespace MediFlow.Domain.Inventory;

public sealed class MedicineBatch
{
    private MedicineBatch() { }

    public MedicineBatch(Guid id, Guid medicineId, string batchNumber, DateOnly expiryDate, long sellingPriceMinor, string currency, DateTime createdAtUtc)
    {
        if (id == Guid.Empty || medicineId == Guid.Empty) throw new ArgumentException("Batch identity is incomplete.");
        var number = batchNumber?.Trim() ?? string.Empty;
        if (number.Length is < 1 or > 100) throw new ArgumentException("Batch number must contain 1 to 100 characters.", nameof(batchNumber));
        if (sellingPriceMinor < 0) throw new ArgumentOutOfRangeException(nameof(sellingPriceMinor), "Selling price cannot be negative.");
        if (currency.Length != 3) throw new ArgumentException("Currency must be an ISO three-letter code.", nameof(currency));

        Id = id;
        MedicineId = medicineId;
        BatchNumber = number;
        ExpiryDate = expiryDate;
        SellingPriceMinor = sellingPriceMinor;
        Currency = currency.ToUpperInvariant();
        CreatedAtUtc = createdAtUtc.Kind == DateTimeKind.Utc ? createdAtUtc : createdAtUtc.ToUniversalTime();
    }

    public Guid Id { get; private set; }
    public Guid MedicineId { get; private set; }
    public Medicine Medicine { get; private set; } = null!;
    public string BatchNumber { get; private set; } = string.Empty;
    public DateOnly ExpiryDate { get; private set; }
    public long SellingPriceMinor { get; private set; }
    public string Currency { get; private set; } = string.Empty;
    public DateTime CreatedAtUtc { get; private set; }
}
