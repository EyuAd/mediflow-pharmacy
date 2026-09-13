namespace MediFlow.Application.Returns;

public interface IReturnService
{
    Task<IReadOnlyCollection<ReturnableSaleSummary>> ListReturnableSalesAsync(CancellationToken cancellationToken);
    Task<SaleReturnSummary> ApproveAsync(ApproveReturnRequest request, Guid actorUserId, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<SaleReturnSummary>> ListApprovedAsync(CancellationToken cancellationToken);
    Task<SaleReturnSummary> ExecuteAsync(Guid returnId, ExecuteReturnRequest request, Guid actorUserId, CancellationToken cancellationToken);
}
