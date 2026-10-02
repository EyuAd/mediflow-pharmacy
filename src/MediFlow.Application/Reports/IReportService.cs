namespace MediFlow.Application.Reports;

public interface IReportService
{
    Task<FinancialReport> GetFinancialReportAsync(DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken);
    Task<InventoryReport> GetInventoryReportAsync(CancellationToken cancellationToken);
    Task<CurrentStockReport> GetCurrentStockReportAsync(string? productKind, bool includeZeroStock, CancellationToken cancellationToken);
}
