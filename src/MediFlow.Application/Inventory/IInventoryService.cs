namespace MediFlow.Application.Inventory;

public interface IInventoryService
{
    Task<IReadOnlyCollection<SupplierSummary>> ListSuppliersAsync(bool includeInactive, CancellationToken cancellationToken);
    Task<SupplierSummary> CreateSupplierAsync(CreateSupplierRequest request, Guid actorUserId, CancellationToken cancellationToken);
    Task<PurchaseSummary> ReceivePurchaseAsync(ReceivePurchaseRequest request, Guid actorUserId, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<PurchaseSummary>> ListPurchasesAsync(CancellationToken cancellationToken);
    Task<IReadOnlyCollection<BatchStockSummary>> ListBatchStockAsync(CancellationToken cancellationToken);
    Task<StockAdjustmentSummary> CreateStockAdjustmentAsync(CreateStockAdjustmentRequest request, Guid actorUserId, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<StockAdjustmentSummary>> ListStockAdjustmentsAsync(CancellationToken cancellationToken);
}
