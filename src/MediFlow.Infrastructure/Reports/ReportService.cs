using MediFlow.Application.Reports;
using MediFlow.Domain.Returns;
using MediFlow.Domain.Sales;
using MediFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MediFlow.Infrastructure.Reports;

public sealed class ReportService(MediFlowDbContext dbContext) : IReportService
{
    private static readonly TimeZoneInfo PharmacyTimeZone = ResolvePharmacyTimeZone();

    public async Task<FinancialReport> GetFinancialReportAsync(DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken)
    {
        if (endDate < startDate) throw new ArgumentException("Report end date cannot be before the start date.");
        if (endDate.DayNumber - startDate.DayNumber > 366) throw new ArgumentException("Financial reports are limited to 367 days at a time.");
        var startUtc = LocalDateStartUtc(startDate);
        var endUtc = LocalDateStartUtc(endDate.AddDays(1));

        var sales = await (from sale in dbContext.Sales.AsNoTracking()
                           join patient in dbContext.Patients on sale.PatientId equals patient.Id into patients
                           from patient in patients.DefaultIfEmpty()
                           join cashier in dbContext.Users on sale.CashierUserId equals cashier.Id
                           where sale.Status == SaleStatuses.Completed && sale.CompletedAtUtc >= startUtc && sale.CompletedAtUtc < endUtc
                           orderby sale.CompletedAtUtc descending
                           select new { Sale = sale, PatientName = patient == null ? null : patient.FullName, CashierName = cashier.FullName })
            .ToListAsync(cancellationToken);
        var saleIds = sales.Select(item => item.Sale.Id).ToArray();

        var saleCosts = await (from allocation in dbContext.SaleItemAllocations.AsNoTracking()
                               join item in dbContext.SaleItems on allocation.SaleItemId equals item.Id
                               where saleIds.Contains(item.SaleId)
                               select new { item.SaleId, allocation.Quantity, allocation.UnitCostMinor }).ToListAsync(cancellationToken);
        var completedReturns = await dbContext.SaleReturns.AsNoTracking()
            .Where(item => item.Status == ReturnStatuses.Completed && item.ExecutedAtUtc >= startUtc && item.ExecutedAtUtc < endUtc)
            .ToListAsync(cancellationToken);
        var returnIds = completedReturns.Select(item => item.Id).ToArray();
        var returnCosts = await (from returned in dbContext.ReturnAllocations.AsNoTracking()
                                 join returnItem in dbContext.ReturnItems on returned.ReturnItemId equals returnItem.Id
                                 join saleItem in dbContext.SaleItems on returnItem.SaleItemId equals saleItem.Id
                                 join original in dbContext.SaleItemAllocations on new { returnItem.SaleItemId, returned.BatchId } equals new { SaleItemId = original.SaleItemId, BatchId = original.BatchId }
                                 where returnIds.Contains(returnItem.ReturnId)
                                 select new { returnItem.ReturnId, saleItem.SaleId, returned.Quantity, original.UnitCostMinor }).ToListAsync(cancellationToken);
        var payments = await dbContext.Payments.AsNoTracking().Where(item => item.ReceivedAtUtc >= startUtc && item.ReceivedAtUtc < endUtc).ToListAsync(cancellationToken);
        var refunds = await dbContext.Refunds.AsNoTracking().Where(item => item.OccurredAtUtc >= startUtc && item.OccurredAtUtc < endUtc).ToListAsync(cancellationToken);
        var returnRows = await (from saleReturn in dbContext.SaleReturns.AsNoTracking()
                                join sale in dbContext.Sales on saleReturn.SaleId equals sale.Id
                                join refund in dbContext.Refunds on saleReturn.Id equals refund.ReturnId
                                join executor in dbContext.Users on saleReturn.ExecutedByUserId equals executor.Id
                                where saleReturn.Status == ReturnStatuses.Completed && saleReturn.ExecutedAtUtc >= startUtc && saleReturn.ExecutedAtUtc < endUtc
                                orderby saleReturn.ExecutedAtUtc descending
                                select new FinancialReturnRow(saleReturn.Id, sale.ReceiptNumber!, saleReturn.ExecutedAtUtc!.Value,
                                    saleReturn.Reason, executor.FullName, refund.Method, refund.Reference, saleReturn.RefundTotalMinor))
            .ToListAsync(cancellationToken);

        var gross = sales.Sum(item => item.Sale.TotalMinor);
        var returnTotal = completedReturns.Sum(item => item.RefundTotalMinor);
        var salesCost = saleCosts.Sum(item => Cost(item.Quantity, item.UnitCostMinor));
        var returnedCost = returnCosts.Sum(item => Cost(item.Quantity, item.UnitCostMinor));
        var estimatedCost = salesCost - returnedCost;
        var methods = PaymentMethods.All.OrderBy(item => item).Select(method =>
        {
            var received = payments.Where(item => item.Method == method).Sum(item => item.AmountMinor);
            var refunded = refunds.Where(item => item.Method == method).Sum(item => item.AmountMinor);
            return new PaymentMethodTotal(method, received, refunded, received - refunded);
        }).Where(item => item.ReceivedMinor != 0 || item.RefundedMinor != 0).ToArray();
        var cashCollected = methods.Where(item => item.Method != PaymentMethods.CustomerCredit).Sum(item => item.NetCollectedMinor);
        var creditReceivedToEnd = await dbContext.Payments.AsNoTracking().Where(item => item.Method == PaymentMethods.CustomerCredit && item.ReceivedAtUtc < endUtc).SumAsync(item => item.AmountMinor, cancellationToken);
        var creditRefundedToEnd = await dbContext.Refunds.AsNoTracking().Where(item => item.Method == PaymentMethods.CustomerCredit && item.OccurredAtUtc < endUtc).SumAsync(item => item.AmountMinor, cancellationToken);

        var daily = Enumerable.Range(0, endDate.DayNumber - startDate.DayNumber + 1).Select(offset => startDate.AddDays(offset)).Select(date =>
        {
            var daySales = sales.Where(item => LocalDate(item.Sale.CompletedAtUtc!.Value) == date).ToArray();
            var dayReturns = completedReturns.Where(item => LocalDate(item.ExecutedAtUtc!.Value) == date).Sum(item => item.RefundTotalMinor);
            var dayGross = daySales.Sum(item => item.Sale.TotalMinor);
            return new DailyFinancialTotal(date, daySales.Length, dayGross, dayReturns, dayGross - dayReturns);
        }).ToArray();
        var rows = sales.Select(row =>
        {
            var rowReturns = completedReturns.Where(item => item.SaleId == row.Sale.Id).Sum(item => item.RefundTotalMinor);
            var rowCost = saleCosts.Where(item => item.SaleId == row.Sale.Id).Sum(item => Cost(item.Quantity, item.UnitCostMinor))
                - returnCosts.Where(item => item.SaleId == row.Sale.Id).Sum(item => Cost(item.Quantity, item.UnitCostMinor));
            return new FinancialSaleRow(row.Sale.Id, row.Sale.ReceiptNumber!, row.Sale.CompletedAtUtc!.Value, row.PatientName,
                row.CashierName, row.Sale.TotalMinor, rowReturns, row.Sale.TotalMinor - rowReturns, rowCost,
                row.Sale.TotalMinor - rowReturns - rowCost);
        }).ToArray();

        return new FinancialReport(startDate, endDate, "ETB", sales.Count, gross, returnTotal, gross - returnTotal,
            cashCollected, creditReceivedToEnd - creditRefundedToEnd, estimatedCost, gross - returnTotal - estimatedCost,
            methods, daily, rows, returnRows);
    }

    private static long Cost(decimal quantity, long unitCostMinor) => checked((long)decimal.Round(quantity * unitCostMinor, 0, MidpointRounding.AwayFromZero));
    private static DateTime LocalDateStartUtc(DateOnly date) => TimeZoneInfo.ConvertTimeToUtc(date.ToDateTime(TimeOnly.MinValue), PharmacyTimeZone);
    private static DateOnly LocalDate(DateTime utc) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), PharmacyTimeZone));
    private static TimeZoneInfo ResolvePharmacyTimeZone()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("E. Africa Standard Time"); }
        catch (TimeZoneNotFoundException) { return TimeZoneInfo.FindSystemTimeZoneById("Africa/Addis_Ababa"); }
    }
}
