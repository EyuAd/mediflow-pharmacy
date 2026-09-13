namespace MediFlow.Application.Reports;

public interface IReportService
{
    Task<FinancialReport> GetFinancialReportAsync(DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken);
}
