namespace MediFlow.Domain.Inventory;

public sealed class Purchase
{
    private Purchase() { }

    public Purchase(Guid id, Guid supplierId, Guid receivedByUserId, string? invoiceNumber, DateTime receivedAtUtc, long totalCostMinor, string currency)
    {
        if (id == Guid.Empty || supplierId == Guid.Empty || receivedByUserId == Guid.Empty) throw new ArgumentException("Purchase identity is incomplete.");
        ArgumentOutOfRangeException.ThrowIfNegative(totalCostMinor);
        var invoice = string.IsNullOrWhiteSpace(invoiceNumber) ? null : invoiceNumber.Trim();
        if (invoice?.Length > 100) throw new ArgumentException("Invoice number cannot exceed 100 characters.", nameof(invoiceNumber));
        if (currency.Length != 3) throw new ArgumentException("Currency must be an ISO three-letter code.", nameof(currency));

        Id = id;
        SupplierId = supplierId;
        ReceivedByUserId = receivedByUserId;
        InvoiceNumber = invoice;
        ReceivedAtUtc = receivedAtUtc.Kind == DateTimeKind.Utc ? receivedAtUtc : receivedAtUtc.ToUniversalTime();
        TotalCostMinor = totalCostMinor;
        Currency = currency.ToUpperInvariant();
    }

    public Guid Id { get; private set; }
    public Guid SupplierId { get; private set; }
    public Supplier Supplier { get; private set; } = null!;
    public Guid ReceivedByUserId { get; private set; }
    public string? InvoiceNumber { get; private set; }
    public DateTime ReceivedAtUtc { get; private set; }
    public long TotalCostMinor { get; private set; }
    public string Currency { get; private set; } = string.Empty;
}
