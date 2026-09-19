using System.Data;
using MediFlow.Application.Sales;
using MediFlow.Domain.Auditing;
using MediFlow.Domain.Sales;
using MediFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MediFlow.Infrastructure.Sales;

public sealed class CreditService(MediFlowDbContext db, TimeProvider clock) : ICreditService
{
    public async Task<IReadOnlyCollection<CreditAccount>> ListAsync(CancellationToken ct)
    {
        var accounts = await (from sale in db.Sales.AsNoTracking()
                              join patient in db.Patients on sale.PatientId equals patient.Id
                              where sale.Status == SaleStatuses.Completed && db.Payments.Any(p => p.SaleId == sale.Id && p.Method == PaymentMethods.CustomerCredit)
                              orderby sale.CompletedAtUtc
                              select new
                              {
                                  sale.Id,
                                  sale.ReceiptNumber,
                                  patient.FullName,
                                  patient.Phone,
                                  sale.Currency,
                                  Credit = db.Payments.Where(p => p.SaleId == sale.Id && p.Method == PaymentMethods.CustomerCredit).Sum(p => p.AmountMinor),
                                  Repaid = db.CreditRepayments.Where(p => p.SaleId == sale.Id).Sum(p => p.AmountMinor),
                                  Refunded = (from refund in db.Refunds
                                              join returned in db.SaleReturns on refund.ReturnId equals returned.Id
                                              where returned.SaleId == sale.Id && refund.Method == PaymentMethods.CustomerCredit
                                              select refund.AmountMinor).Sum()
                              }).ToListAsync(ct);
        return accounts.Select(a => new CreditAccount(a.Id, a.ReceiptNumber!, a.FullName ?? a.Phone ?? "Customer",
            a.Credit, a.Repaid, a.Refunded, a.Credit - a.Repaid - a.Refunded, a.Currency)).ToArray();
    }

    public async Task<IReadOnlyCollection<RepaymentSummary>> HistoryAsync(CancellationToken ct) =>
        await SummaryQuery().ToListAsync(ct);

    public async Task<RepaymentSummary> ReceiveAsync(Guid saleId, RepaymentRequest request, Guid actor, CancellationToken ct)
    {
        // A shared row lock serializes repayments and credit refunds for this sale.
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        var sale = await db.Sales.FromSqlInterpolated($"SELECT * FROM sales WHERE \"Id\" = {saleId} FOR UPDATE").SingleOrDefaultAsync(ct)
            ?? throw new KeyNotFoundException("Sale was not found.");
        var existing = await db.CreditRepayments.SingleOrDefaultAsync(p => p.IdempotencyKey == request.IdempotencyKey, ct);
        if (existing is not null)
        {
            if (existing.SaleId != saleId || existing.AmountMinor != request.AmountMinor || existing.Method != request.Method ||
                existing.Reference != (string.IsNullOrWhiteSpace(request.Reference) ? null : request.Reference.Trim()))
                throw new InvalidOperationException("This payment reference was already used for a different repayment.");
            return await SummaryQuery(existing.Id).SingleAsync(ct);
        }
        if (sale.Status != SaleStatuses.Completed || !sale.PatientId.HasValue)
            throw new InvalidOperationException("Repayments require a completed customer credit sale.");
        var credit = await db.Payments.Where(p => p.SaleId == saleId && p.Method == PaymentMethods.CustomerCredit).SumAsync(p => p.AmountMinor, ct);
        var repaid = await db.CreditRepayments.Where(p => p.SaleId == saleId).SumAsync(p => p.AmountMinor, ct);
        var refunded = await (from refund in db.Refunds
                              join returned in db.SaleReturns on refund.ReturnId equals returned.Id
                              where returned.SaleId == saleId && refund.Method == PaymentMethods.CustomerCredit
                              select refund.AmountMinor).SumAsync(ct);
        if (request.AmountMinor > credit - repaid - refunded)
            throw new InvalidOperationException("The repayment exceeds the remaining credit balance. Refresh the account.");
        var now = clock.GetUtcNow().UtcDateTime;
        var payment = new CreditRepayment(Guid.NewGuid(), saleId, request.IdempotencyKey, request.AmountMinor,
            request.Method, sale.Currency, request.Reference, actor, now);
        db.CreditRepayments.Add(payment);
        db.AuditEvents.Add(new AuditEvent(Guid.NewGuid(), actor, "credit.repayment_received", "CreditRepayment", payment.Id.ToString(), null, now));
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return await SummaryQuery(payment.Id).SingleAsync(ct);
    }

    private IQueryable<RepaymentSummary> SummaryQuery(Guid? id = null) =>
        from payment in db.CreditRepayments.AsNoTracking()
        join sale in db.Sales on payment.SaleId equals sale.Id
        join patient in db.Patients on sale.PatientId equals patient.Id
        join cashier in db.Users on payment.ReceivedByUserId equals cashier.Id
        where id == null || payment.Id == id
        orderby payment.ReceivedAtUtc descending
        select new RepaymentSummary(payment.Id, sale.Id, sale.ReceiptNumber!, patient.FullName ?? patient.Phone ?? "Customer",
            payment.AmountMinor, payment.Method, payment.Currency, payment.Reference, cashier.FullName, payment.ReceivedAtUtc);
}
