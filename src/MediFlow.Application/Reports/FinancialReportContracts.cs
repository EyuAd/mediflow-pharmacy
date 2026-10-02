namespace MediFlow.Application.Reports;

public sealed record PaymentMethodTotal(string Method, long ReceivedMinor, long RefundedMinor, long NetCollectedMinor);
public sealed record ProductKindTotal(string ProductKind, long GrossSalesMinor, long ReturnsMinor, long NetRevenueMinor);
public sealed record DailyFinancialTotal(DateOnly Date, int SaleCount, long GrossSalesMinor, long ReturnsMinor, long NetRevenueMinor);
public sealed record FinancialSaleRow(Guid SaleId, string ReceiptNumber, DateTime CompletedAtUtc, string? PatientName, string CashierName, long GrossMinor, long ReturnsMinor, long NetMinor, long EstimatedCostMinor, long EstimatedProfitMinor);
public sealed record FinancialReturnRow(Guid ReturnId, string ReceiptNumber, DateTime ExecutedAtUtc, string Reason, string ExecutedBy, string RefundMethod, string? Reference, long RefundMinor);
public sealed record LowStockItem(Guid MedicineId, string MedicineName, string? Strength, decimal QuantityOnHand, decimal ReservedQuantity, decimal AvailableQuantity, decimal ReorderLevel);
public sealed record ExpiryRiskItem(Guid BatchId, string MedicineName, string BatchNumber, DateOnly ExpiryDate, decimal QuantityOnHand, long CostValueMinor, long RetailValueMinor, bool IsExpired);
public sealed record InventoryReport(DateTime GeneratedAtUtc, string Currency, int MedicineCount, int BatchCount, decimal TotalUnitsOnHand,
    long InventoryCostMinor, long PotentialRetailMinor, long PotentialMarginMinor, long ExpiredCostMinor,
    IReadOnlyCollection<LowStockItem> LowStockItems, IReadOnlyCollection<ExpiryRiskItem> ExpiryRiskItems);
public sealed record CurrentStockRow(Guid BatchId, Guid ProductId, string ProductName, string ProductKind, string? Strength,
    string SellingUnit, string BatchNumber, DateOnly ExpiryDate, decimal QuantityOnHand, decimal ReservedQuantity,
    decimal AvailableQuantity, long UnitCostMinor, long SellingPriceMinor, long StockValueMinor, long RetailValueMinor,
    bool IsExpired, bool IsActive);
public sealed record CurrentStockReport(DateTime GeneratedAtUtc, string Currency, string? ProductKind, bool IncludeZeroStock,
    int ProductCount, int BatchCount, long StockValueMinor, long RetailValueMinor, IReadOnlyCollection<CurrentStockRow> Rows);
public sealed record FinancialReport(
    DateOnly From, DateOnly To, string Currency, int SaleCount, long GrossSalesMinor, long ReturnsMinor,
    long NetRevenueMinor, long CashCollectedMinor, long OutstandingCreditMinor, long EstimatedCostMinor,
    long EstimatedGrossProfitMinor, IReadOnlyCollection<PaymentMethodTotal> PaymentMethods,
    IReadOnlyCollection<DailyFinancialTotal> DailyTotals, IReadOnlyCollection<FinancialSaleRow> Sales,
    IReadOnlyCollection<FinancialReturnRow> Returns, IReadOnlyCollection<ProductKindTotal>? ProductKinds = null);
