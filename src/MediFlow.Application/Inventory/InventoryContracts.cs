namespace MediFlow.Application.Inventory;

public sealed record SupplierSummary(Guid Id, string Name, string? Phone, string? Address, bool IsActive);
public sealed record CreateSupplierRequest(string Name, string? Phone, string? Address);
public sealed record ReceivePurchaseItemRequest(Guid MedicineId, string BatchNumber, DateOnly ExpiryDate, decimal Quantity, long UnitCostMinor, long SellingPriceMinor);
public sealed record ReceivePurchaseRequest(Guid SupplierId, string? InvoiceNumber, IReadOnlyCollection<ReceivePurchaseItemRequest> Items);
public sealed record PurchaseSummary(Guid Id, string SupplierName, string? InvoiceNumber, DateTime ReceivedAtUtc, long TotalCostMinor, string Currency, int ItemCount);
public sealed record BatchStockSummary(Guid BatchId, Guid MedicineId, string MedicineName, string? Strength, string BatchNumber, DateOnly ExpiryDate, decimal QuantityOnHand, long SellingPriceMinor, string Currency, bool IsExpired, bool ExpiresSoon);
public sealed record CreateStockAdjustmentRequest(Guid BatchId, decimal QuantityDelta, string Reason);
public sealed record StockAdjustmentSummary(Guid Id, Guid BatchId, string MedicineName, string BatchNumber, decimal QuantityDelta, string Reason, string ActorName, DateTime OccurredAtUtc);
