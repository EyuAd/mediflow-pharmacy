using System.Data;
using MediFlow.Application.Returns;
using MediFlow.Domain.Auditing;
using MediFlow.Domain.Inventory;
using MediFlow.Domain.Returns;
using MediFlow.Domain.Sales;
using MediFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace MediFlow.Infrastructure.Returns;

public sealed class ReturnService(MediFlowDbContext dbContext, TimeProvider timeProvider) : IReturnService
{
    public async Task<IReadOnlyCollection<ReturnableSaleSummary>> ListReturnableSalesAsync(CancellationToken cancellationToken)
    {
        var sales = await (from sale in dbContext.Sales.AsNoTracking()
                           join patient in dbContext.Patients on sale.PatientId equals patient.Id into patients
                           from patient in patients.DefaultIfEmpty()
                           where sale.Status == SaleStatuses.Completed
                           orderby sale.CompletedAtUtc descending
                           select new { Sale = sale, PatientName = patient == null ? null : patient.FullName }).Take(100).ToListAsync(cancellationToken);
        var saleIds = sales.Select(item => item.Sale.Id).ToArray();
        var items = await dbContext.SaleItems.AsNoTracking().Where(item => saleIds.Contains(item.SaleId)).ToListAsync(cancellationToken);
        var itemIds = items.Select(item => item.Id).ToArray();
        var returned = await dbContext.ReturnItems.AsNoTracking().Where(item => itemIds.Contains(item.SaleItemId))
            .GroupBy(item => item.SaleItemId).Select(group => new { SaleItemId = group.Key, Quantity = group.Sum(item => item.Quantity) })
            .ToDictionaryAsync(item => item.SaleItemId, item => item.Quantity, cancellationToken);
        return sales.Select(row => new ReturnableSaleSummary(row.Sale.Id, row.Sale.ReceiptNumber!, row.Sale.CompletedAtUtc!.Value,
            row.PatientName, row.Sale.TotalMinor, row.Sale.Currency, items.Where(item => item.SaleId == row.Sale.Id)
                .Select(item => new ReturnableItemSummary(item.Id, item.MedicineNameSnapshot, item.Quantity,
                    item.Quantity - returned.GetValueOrDefault(item.Id), item.LineTotalMinor)).Where(item => item.ReturnableQuantity > 0).ToArray()))
            .Where(item => item.Items.Count > 0).ToArray();
    }

    public async Task<SaleReturnSummary> ApproveAsync(ApproveReturnRequest request, Guid actorUserId, CancellationToken cancellationToken)
    {
        if (request.Items is null || request.Items.Count is < 1 or > 50) throw new ArgumentException("A return must contain 1 to 50 items.");
        if (request.Items.Any(item => item.Quantity <= 0)) throw new ArgumentException("Every return quantity must be greater than zero.");
        if (request.Items.Select(item => item.SaleItemId).Distinct().Count() != request.Items.Count) throw new ArgumentException("Each sale item can appear only once.");
        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var sale = await dbContext.Sales.SingleOrDefaultAsync(item => item.Id == request.SaleId && item.Status == SaleStatuses.Completed, cancellationToken)
            ?? throw new ArgumentException("Select a completed sale.");
        var requestedIds = request.Items.Select(item => item.SaleItemId).ToArray();
        var saleItems = await dbContext.SaleItems.Where(item => item.SaleId == sale.Id && requestedIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        if (saleItems.Count != requestedIds.Length) throw new ArgumentException("Every return item must belong to the selected sale.");

        var existingItems = await dbContext.ReturnItems.AsNoTracking().Where(item => requestedIds.Contains(item.SaleItemId)).ToListAsync(cancellationToken);
        var prepared = new List<(ReturnItem Item, List<ReturnAllocation> Allocations)>();
        var returnId = Guid.NewGuid();
        long refundTotal = 0;
        foreach (var input in request.Items)
        {
            var sold = saleItems[input.SaleItemId];
            var previousQuantity = existingItems.Where(item => item.SaleItemId == sold.Id).Sum(item => item.Quantity);
            var available = sold.Quantity - previousQuantity;
            if (input.Quantity > available) throw new InvalidOperationException($"Return quantity for {sold.MedicineNameSnapshot} exceeds {available} remaining.");
            var previousRefund = existingItems.Where(item => item.SaleItemId == sold.Id).Sum(item => item.RefundMinor);
            var refundMinor = input.Quantity == available
                ? sold.LineTotalMinor - previousRefund
                : checked((long)decimal.Round(input.Quantity / sold.Quantity * sold.LineTotalMinor, 0, MidpointRounding.AwayFromZero));
            var returnItem = new ReturnItem(Guid.NewGuid(), returnId, sold.Id, input.Quantity, refundMinor);
            var original = await (from allocation in dbContext.SaleItemAllocations.AsNoTracking()
                                  join batch in dbContext.MedicineBatches on allocation.BatchId equals batch.Id
                                  where allocation.SaleItemId == sold.Id
                                  orderby batch.ExpiryDate, batch.CreatedAtUtc
                                  select allocation).ToListAsync(cancellationToken);
            var priorAllocations = await (from allocation in dbContext.ReturnAllocations.AsNoTracking()
                                          join item in dbContext.ReturnItems on allocation.ReturnItemId equals item.Id
                                          where item.SaleItemId == sold.Id
                                          select allocation).ToListAsync(cancellationToken);
            var remaining = input.Quantity;
            var allocations = new List<ReturnAllocation>();
            foreach (var source in original)
            {
                var batchAvailable = source.Quantity - priorAllocations.Where(item => item.BatchId == source.BatchId).Sum(item => item.Quantity);
                if (batchAvailable <= 0) continue;
                var quantity = Math.Min(batchAvailable, remaining);
                allocations.Add(new ReturnAllocation(Guid.NewGuid(), returnItem.Id, source.BatchId, quantity));
                remaining -= quantity;
                if (remaining == 0) break;
            }
            if (remaining > 0) throw new InvalidOperationException("Original batch allocation could not satisfy the return.");
            prepared.Add((returnItem, allocations)); refundTotal = checked(refundTotal + refundMinor);
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var saleReturn = new SaleReturn(returnId, sale.Id, request.Reason, refundTotal, sale.Currency, actorUserId, now);
        dbContext.SaleReturns.Add(saleReturn);
        foreach (var entry in prepared) { dbContext.ReturnItems.Add(entry.Item); dbContext.ReturnAllocations.AddRange(entry.Allocations); }
        dbContext.AuditEvents.Add(new AuditEvent(Guid.NewGuid(), actorUserId, "return.approved", "SaleReturn", returnId.ToString(), saleReturn.Reason, now));
        await SaveSerializableAsync(transaction, "Sale activity changed while the return was approved. Review it and try again.", cancellationToken);
        return await GetSummaryAsync(returnId, cancellationToken);
    }

    public async Task<IReadOnlyCollection<SaleReturnSummary>> ListApprovedAsync(CancellationToken cancellationToken)
    {
        var ids = await dbContext.SaleReturns.AsNoTracking().Where(item => item.Status == ReturnStatuses.Approved)
            .OrderBy(item => item.ApprovedAtUtc).Select(item => item.Id).Take(100).ToListAsync(cancellationToken);
        var results = new List<SaleReturnSummary>();
        foreach (var id in ids) results.Add(await GetSummaryAsync(id, cancellationToken));
        return results;
    }

    public async Task<SaleReturnSummary> ExecuteAsync(Guid returnId, ExecuteReturnRequest request, Guid actorUserId, CancellationToken cancellationToken)
    {
        if (request.IdempotencyKey == Guid.Empty) throw new ArgumentException("A return idempotency key is required.");
        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
        var saleReturn = await dbContext.SaleReturns.FromSqlInterpolated($"SELECT * FROM sale_returns WHERE \"Id\" = {returnId} FOR UPDATE").SingleOrDefaultAsync(cancellationToken)
            ?? throw new KeyNotFoundException("Return was not found.");
        if (saleReturn.Status == ReturnStatuses.Completed && saleReturn.CompletionKey == request.IdempotencyKey)
        {
            await transaction.CommitAsync(cancellationToken); return await GetSummaryAsync(returnId, cancellationToken);
        }
        if (saleReturn.Status != ReturnStatuses.Approved) throw new InvalidOperationException("Only an approved return can be executed.");
        await dbContext.Sales.FromSqlInterpolated($"SELECT * FROM sales WHERE \"Id\" = {saleReturn.SaleId} FOR UPDATE").SingleAsync(cancellationToken);
        if (request.RefundMethod == PaymentMethods.CustomerCredit)
        {
            var credit = await dbContext.Payments.Where(p => p.SaleId == saleReturn.SaleId && p.Method == PaymentMethods.CustomerCredit).SumAsync(p => p.AmountMinor, cancellationToken);
            var repaid = await dbContext.CreditRepayments.Where(p => p.SaleId == saleReturn.SaleId).SumAsync(p => p.AmountMinor, cancellationToken);
            var credited = await (from refundEntry in dbContext.Refunds
                                  join returned in dbContext.SaleReturns on refundEntry.ReturnId equals returned.Id
                                  where returned.SaleId == saleReturn.SaleId && refundEntry.Method == PaymentMethods.CustomerCredit
                                  select refundEntry.AmountMinor).SumAsync(cancellationToken);
            if (saleReturn.RefundTotalMinor > credit - repaid - credited)
                throw new InvalidOperationException("This refund exceeds the unpaid credit balance. An administrator must review the refund method.");
        }
        if (request.RefundMethod != PaymentMethods.Cash && string.IsNullOrWhiteSpace(request.Reference))
        {
            throw new ArgumentException("Non-cash refunds require a reference.");
        }
        if (request.RefundMethod != PaymentMethods.CustomerCredit)
        {
            var collected = await dbContext.Payments.Where(p => p.SaleId == saleReturn.SaleId && p.Method != PaymentMethods.CustomerCredit).SumAsync(p => p.AmountMinor, cancellationToken)
                + await dbContext.CreditRepayments.Where(p => p.SaleId == saleReturn.SaleId).SumAsync(p => p.AmountMinor, cancellationToken);
            var refunded = await (from refundEntry in dbContext.Refunds
                                  join returned in dbContext.SaleReturns on refundEntry.ReturnId equals returned.Id
                                  where returned.SaleId == saleReturn.SaleId && refundEntry.Method != PaymentMethods.CustomerCredit
                                  select refundEntry.AmountMinor).SumAsync(cancellationToken);
            if (saleReturn.RefundTotalMinor > collected - refunded)
                throw new InvalidOperationException("This refund exceeds the money collected for the sale. Unpaid credit must be refunded as customer credit.");
        }
        if (request.RefundMethod == PaymentMethods.CustomerCredit &&
            !await dbContext.Sales.AnyAsync(item => item.Id == saleReturn.SaleId && item.PatientId.HasValue, cancellationToken))
            throw new ArgumentException("Customer-credit refunds require an identified patient.");
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var refund = new Refund(Guid.NewGuid(), saleReturn.Id, request.RefundMethod, saleReturn.RefundTotalMinor,
            saleReturn.Currency, request.Reference, actorUserId, now);
        var allocations = await (from allocation in dbContext.ReturnAllocations
                                 join item in dbContext.ReturnItems on allocation.ReturnItemId equals item.Id
                                 where item.ReturnId == returnId
                                 select allocation).ToListAsync(cancellationToken);
        foreach (var allocation in allocations)
            dbContext.StockMovements.Add(new StockMovement(Guid.NewGuid(), allocation.BatchId, allocation.Quantity,
                "SaleReturn", "SaleReturn", returnId, actorUserId, now));
        dbContext.Refunds.Add(refund); saleReturn.Complete(actorUserId, request.IdempotencyKey, now);
        dbContext.AuditEvents.Add(new AuditEvent(Guid.NewGuid(), actorUserId, "return.executed", "SaleReturn", returnId.ToString(), saleReturn.Reason, now));
        await SaveSerializableAsync(transaction, "The return changed while it was executed. Refresh before retrying.", cancellationToken);
        return await GetSummaryAsync(returnId, cancellationToken);
    }

    private async Task<SaleReturnSummary> GetSummaryAsync(Guid id, CancellationToken cancellationToken)
    {
        var header = await (from saleReturn in dbContext.SaleReturns.AsNoTracking()
                            join sale in dbContext.Sales on saleReturn.SaleId equals sale.Id
                            join approver in dbContext.Users on saleReturn.ApprovedByUserId equals approver.Id
                            join executor in dbContext.Users on saleReturn.ExecutedByUserId equals executor.Id into executors
                            from executor in executors.DefaultIfEmpty()
                            where saleReturn.Id == id
                            select new { Return = saleReturn, sale.ReceiptNumber, ApprovedBy = approver.FullName, ExecutedBy = executor == null ? null : executor.FullName })
            .SingleAsync(cancellationToken);
        var items = await (from item in dbContext.ReturnItems.AsNoTracking()
                           join saleItem in dbContext.SaleItems on item.SaleItemId equals saleItem.Id
                           where item.ReturnId == id
                           select new ReturnItemSummary(item.SaleItemId, saleItem.MedicineNameSnapshot, item.Quantity, item.RefundMinor))
            .ToListAsync(cancellationToken);
        return new SaleReturnSummary(header.Return.Id, header.Return.SaleId, header.ReceiptNumber!, header.Return.Status,
            header.Return.Reason, header.Return.RefundTotalMinor, header.Return.Currency, header.ApprovedBy,
            header.Return.ApprovedAtUtc, header.ExecutedBy, header.Return.ExecutedAtUtc, items);
    }

    private async Task SaveSerializableAsync(Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction, string conflictMessage, CancellationToken cancellationToken)
    {
        try { await dbContext.SaveChangesAsync(cancellationToken); await transaction.CommitAsync(cancellationToken); }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.SerializationFailure)
        { throw new InvalidOperationException(conflictMessage, exception); }
    }
}
