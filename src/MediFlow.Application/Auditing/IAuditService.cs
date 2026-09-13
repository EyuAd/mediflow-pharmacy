namespace MediFlow.Application.Auditing;

public interface IAuditService
{
    Task<IReadOnlyCollection<AuditEntrySummary>> ListAsync(string? search, DateOnly? startDate, DateOnly? endDate, CancellationToken cancellationToken);
}
