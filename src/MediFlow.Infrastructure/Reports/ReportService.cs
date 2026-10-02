using MediFlow.Application.Reports;
using MediFlow.Domain.Returns;
using MediFlow.Domain.Sales;
using MediFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MediFlow.Infrastructure.Reports;

public sealed class ReportService(MediFlowDbContext dbContext, TimeProvider timeProvider) : IReportService
{
    private static readonly TimeZoneInfo PharmacyTimeZone = ResolvePharmacyTimeZone();
    private static readonly string[] ProductKinds = ["Medicine", "Cosmetic"];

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
        var repayments = await dbContext.CreditRepayments.AsNoTracking().Where(item => item.ReceivedAtUtc >= startUtc && item.ReceivedAtUtc < endUtc).ToListAsync(cancellationToken);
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
            var received = payments.Where(item => item.Method == method).Sum(item => item.AmountMinor)
                + repayments.Where(item => item.Method == method).Sum(item => item.AmountMinor);
            var refunded = refunds.Where(item => item.Method == method).Sum(item => item.AmountMinor);
            return new PaymentMethodTotal(method, received, refunded, received - refunded);
        }).Where(item => item.ReceivedMinor != 0 || item.RefundedMinor != 0).ToArray();
        var cashCollected = methods.Where(item => item.Method != PaymentMethods.CustomerCredit).Sum(item => item.NetCollectedMinor);
        var creditReceivedToEnd = await dbContext.Payments.AsNoTracking().Where(item => item.Method == PaymentMethods.CustomerCredit && item.ReceivedAtUtc < endUtc).SumAsync(item => item.AmountMinor, cancellationToken);
        var creditRefundedToEnd = await dbContext.Refunds.AsNoTracking().Where(item => item.Method == PaymentMethods.CustomerCredit && item.OccurredAtUtc < endUtc).SumAsync(item => item.AmountMinor, cancellationToken);
        var creditRepaidToEnd = await dbContext.CreditRepayments.AsNoTracking().Where(item => item.ReceivedAtUtc < endUtc).SumAsync(item => item.AmountMinor, cancellationToken);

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

        var productSales = await (from item in dbContext.SaleItems.AsNoTracking()
                                  join product in dbContext.Medicines on item.MedicineId equals product.Id
                                  where saleIds.Contains(item.SaleId)
                                  select new { product.ProductKind, item.LineTotalMinor }).ToListAsync(cancellationToken);
        var productReturns = await (from item in dbContext.ReturnItems.AsNoTracking()
                                    join saleItem in dbContext.SaleItems on item.SaleItemId equals saleItem.Id
                                    join product in dbContext.Medicines on saleItem.MedicineId equals product.Id
                                    where returnIds.Contains(item.ReturnId)
                                    select new { product.ProductKind, item.RefundMinor }).ToListAsync(cancellationToken);
        var productKinds = ProductKinds.Select(kind =>
        {
            var kindGross = productSales.Where(item => item.ProductKind == kind).Sum(item => item.LineTotalMinor);
            var kindReturns = productReturns.Where(item => item.ProductKind == kind).Sum(item => item.RefundMinor);
            return new ProductKindTotal(kind, kindGross, kindReturns, kindGross - kindReturns);
        }).ToArray();

        return new FinancialReport(startDate, endDate, "ETB", sales.Count, gross, returnTotal, gross - returnTotal,
            cashCollected, creditReceivedToEnd - creditRefundedToEnd - creditRepaidToEnd, estimatedCost, gross - returnTotal - estimatedCost,
            methods, daily, rows, returnRows, productKinds);
    }

    public async Task<InventoryReport> GetInventoryReportAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(now, PharmacyTimeZone));
        var riskDate = today.AddDays(90);
        var batches = await (from batch in dbContext.MedicineBatches.AsNoTracking()
                             join medicine in dbContext.Medicines on batch.MedicineId equals medicine.Id
                             join purchaseItem in dbContext.PurchaseItems on batch.Id equals purchaseItem.BatchId
                             select new
                             {
                                 Batch = batch,
                                 MedicineName = medicine.Name,
                                 medicine.Strength,
                                 medicine.ReorderLevel,
                                 purchaseItem.UnitCostMinor,
                                 OnHand = dbContext.StockMovements.Where(item => item.BatchId == batch.Id).Sum(item => item.QuantityDelta),
                                 Reserved = (from allocation in dbContext.SaleItemAllocations
                                             join saleItem in dbContext.SaleItems on allocation.SaleItemId equals saleItem.Id
                                             join sale in dbContext.Sales on saleItem.SaleId equals sale.Id
                                             where allocation.BatchId == batch.Id && sale.Status == SaleStatuses.Submitted
                                             select allocation.Quantity).Sum(),
                             }).ToListAsync(cancellationToken);
        var medicineGroups = batches.GroupBy(item => new { item.Batch.MedicineId, item.MedicineName, item.Strength, item.ReorderLevel });
        var lowStock = medicineGroups.Select(group =>
        {
            var onHand = group.Sum(item => item.OnHand);
            var reserved = group.Sum(item => item.Reserved);
            return new LowStockItem(group.Key.MedicineId, group.Key.MedicineName, group.Key.Strength, onHand, reserved,
                onHand - reserved, group.Key.ReorderLevel);
        }).Where(item => item.AvailableQuantity <= item.ReorderLevel).OrderBy(item => item.AvailableQuantity).ToArray();
        var expiry = batches.Where(item => item.OnHand > 0 && item.Batch.ExpiryDate <= riskDate).OrderBy(item => item.Batch.ExpiryDate)
            .Select(item => new ExpiryRiskItem(item.Batch.Id, item.MedicineName, item.Batch.BatchNumber, item.Batch.ExpiryDate,
                item.OnHand, Cost(item.OnHand, item.UnitCostMinor), Cost(item.OnHand, item.Batch.SellingPriceMinor), item.Batch.ExpiryDate < today)).ToArray();
        var positive = batches.Where(item => item.OnHand > 0).ToArray();
        var inventoryCost = positive.Sum(item => Cost(item.OnHand, item.UnitCostMinor));
        var retail = positive.Sum(item => Cost(item.OnHand, item.Batch.SellingPriceMinor));
        return new InventoryReport(now, "ETB", medicineGroups.Count(), positive.Length, positive.Sum(item => item.OnHand),
            inventoryCost, retail, retail - inventoryCost, expiry.Where(item => item.IsExpired).Sum(item => item.CostValueMinor),
            lowStock, expiry);
    }

    public async Task<CurrentStockReport> GetCurrentStockReportAsync(string? productKind, bool includeZeroStock, CancellationToken cancellationToken)
    {
        if (productKind is not null && !ProductKinds.Contains(productKind))
            throw new ArgumentException("Product section must be Medicine or Cosmetic.");
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var today = LocalDate(now);
        // One SQL snapshot keeps quantities and reservations consistent during checkout.
        var batches = await (from batch in dbContext.MedicineBatches.AsNoTracking()
                             join product in dbContext.Medicines on batch.MedicineId equals product.Id
                             join purchase in dbContext.PurchaseItems on batch.Id equals purchase.BatchId
                             where productKind == null || product.ProductKind == productKind
                             orderby product.Name, batch.ExpiryDate, batch.BatchNumber, batch.Id
                             select new
                             {
                                 Batch = batch,
                                 Product = product,
                                 purchase.UnitCostMinor,
                                 OnHand = dbContext.StockMovements.Where(item => item.BatchId == batch.Id).Sum(item => item.QuantityDelta),
                                 Reserved = (from allocation in dbContext.SaleItemAllocations
                                             join item in dbContext.SaleItems on allocation.SaleItemId equals item.Id
                                             join sale in dbContext.Sales on item.SaleId equals sale.Id
                                             where allocation.BatchId == batch.Id && sale.Status == SaleStatuses.Submitted
                                             select allocation.Quantity).Sum(),
                             }).ToListAsync(cancellationToken);
        var rows = batches.Where(item => includeZeroStock || item.OnHand != 0)
            .Select(item => new CurrentStockRow(item.Batch.Id, item.Product.Id, item.Product.Name, item.Product.ProductKind,
                item.Product.Strength, item.Product.SellingUnit, item.Batch.BatchNumber, item.Batch.ExpiryDate,
                item.OnHand, item.Reserved, item.OnHand - item.Reserved, item.UnitCostMinor, item.Batch.SellingPriceMinor,
                Cost(item.OnHand, item.UnitCostMinor), Cost(item.OnHand, item.Batch.SellingPriceMinor),
                item.Batch.ExpiryDate < today, item.Product.IsActive)).ToArray();
        return new CurrentStockReport(now, "ETB", productKind, includeZeroStock, rows.Select(item => item.ProductId).Distinct().Count(),
            rows.Length, rows.Sum(item => item.StockValueMinor), rows.Sum(item => item.RetailValueMinor), rows);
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
