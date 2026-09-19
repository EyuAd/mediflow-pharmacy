namespace MediFlow.Application.Sales;

public interface ISalesService
{
    Task CancelAsync(Guid saleId, string reason, Guid actorUserId, bool isAdmin, CancellationToken cancellationToken);
    Task<SaleSummary> CreateDraftAsync(CreateDraftSaleRequest request, Guid actorUserId, CancellationToken cancellationToken);
    Task<SaleSummary> SubmitAsync(Guid saleId, SubmitSaleRequest request, Guid actorUserId, bool isAdmin, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<SaleSummary>> ListMyDraftsAsync(Guid actorUserId, bool isAdmin, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<SaleSummary>> ListCashierQueueAsync(CancellationToken cancellationToken);
    Task<ReceiptDetails> CompleteSaleAsync(Guid saleId, CompleteSaleRequest request, Guid actorUserId, CancellationToken cancellationToken);
    Task<ReceiptDetails> GetReceiptAsync(Guid saleId, CancellationToken cancellationToken);
}
