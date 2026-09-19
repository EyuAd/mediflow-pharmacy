namespace MediFlow.Application.Sales;

public sealed record CreditAccount(Guid SaleId, string ReceiptNumber, string CustomerName, long CreditMinor,
    long RepaidMinor, long CreditRefundedMinor, long OutstandingMinor, string Currency);
public sealed record RepaymentRequest(Guid IdempotencyKey, long AmountMinor, string Method, string? Reference);
public sealed record RepaymentSummary(Guid Id, Guid SaleId, string SaleReceiptNumber, string CustomerName,
    long AmountMinor, string Method, string Currency, string? Reference, string CashierName, DateTime ReceivedAtUtc);
public interface ICreditService
{
    Task<IReadOnlyCollection<CreditAccount>> ListAsync(CancellationToken ct);
    Task<IReadOnlyCollection<RepaymentSummary>> HistoryAsync(CancellationToken ct);
    Task<RepaymentSummary> ReceiveAsync(Guid saleId, RepaymentRequest request, Guid actor, CancellationToken ct);
}
