using System.Data;
using MediFlow.Application.Sales;
using MediFlow.Domain.Auditing;
using MediFlow.Domain.Sales;
using MediFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace MediFlow.Infrastructure.Sales;

public sealed class SalesService(MediFlowDbContext dbContext, TimeProvider timeProvider) : ISalesService
{
    public async Task<SaleSummary> CreateDraftAsync(CreateDraftSaleRequest request, Guid actorUserId, CancellationToken cancellationToken)
    {
        if (request.Items.Count is < 1 or > 50) throw new ArgumentException("A sale must contain 1 to 50 medicine items.");
        if (request.Items.Any(item => item.Quantity <= 0)) throw new ArgumentException("Every sale quantity must be greater than zero.");
        if (request.Items.Select(item => item.MedicineId).Distinct().Count() != request.Items.Count) throw new ArgumentException("Each medicine can appear only once in a sale.");

        if (request.PatientId.HasValue && !await dbContext.Patients.AnyAsync(item => item.Id == request.PatientId, cancellationToken))
            throw new ArgumentException("Selected patient was not found.");

        if (request.PrescriptionId.HasValue)
        {
            var prescription = await dbContext.Prescriptions.AsNoTracking().SingleOrDefaultAsync(item => item.Id == request.PrescriptionId, cancellationToken)
                ?? throw new ArgumentException("Selected prescription was not found.");
            if (request.PatientId.HasValue && prescription.PatientId.HasValue && request.PatientId != prescription.PatientId)
                throw new ArgumentException("The selected prescription belongs to a different patient.");
        }

        var ids = request.Items.Select(item => item.MedicineId).ToArray();
        var medicines = await dbContext.Medicines.AsNoTracking().Where(item => ids.Contains(item.Id) && item.IsActive)
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        if (medicines.Count != ids.Length) throw new ArgumentException("Every sale item must reference an active medicine.");

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var sale = new Sale(Guid.NewGuid(), actorUserId, request.PatientId, request.PrescriptionId, now);
        dbContext.Sales.Add(sale);
        foreach (var input in request.Items)
            dbContext.SaleItems.Add(new SaleItem(Guid.NewGuid(), sale.Id, input.MedicineId, medicines[input.MedicineId].Name, input.Quantity));
        AddAudit(actorUserId, "sale.draft_created", sale.Id, null, now);
        await dbContext.SaveChangesAsync(cancellationToken);
        return await GetSummaryAsync(sale.Id, cancellationToken);
    }

    public async Task<SaleSummary> SubmitAsync(Guid saleId, SubmitSaleRequest request, Guid actorUserId, bool isAdmin, CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var sale = await dbContext.Sales.SingleOrDefaultAsync(item => item.Id == saleId, cancellationToken)
            ?? throw new KeyNotFoundException("Sale was not found.");
        if (!isAdmin && sale.PharmacistUserId != actorUserId) throw new UnauthorizedAccessException("You can submit only your own drafts.");
        if (sale.Status != SaleStatuses.Draft) throw new InvalidOperationException("The sale has already been submitted.");

        var items = await dbContext.SaleItems.Where(item => item.SaleId == sale.Id).ToListAsync(cancellationToken);
        var medicineIds = items.Select(item => item.MedicineId).ToArray();
        var medicines = await dbContext.Medicines.AsNoTracking().Where(item => medicineIds.Contains(item.Id)).ToDictionaryAsync(item => item.Id, cancellationToken);
        var covered = sale.PrescriptionId.HasValue
            ? await dbContext.PrescriptionItems.AsNoTracking().Where(item => item.PrescriptionId == sale.PrescriptionId && medicineIds.Contains(item.MedicineId)).Select(item => item.MedicineId).ToListAsync(cancellationToken)
            : [];
        var overrideMap = (request.Overrides ?? []).GroupBy(item => item.MedicineId).ToDictionary(group => group.Key, group => group.Last().Reason);
        var now = timeProvider.GetUtcNow().UtcDateTime;
        foreach (var medicineId in medicineIds.Where(id => medicines[id].RequiresPrescription && !covered.Contains(id)))
        {
            if (!overrideMap.TryGetValue(medicineId, out var reason)) throw new ArgumentException($"An override reason is required for {medicines[medicineId].Name}.");
            var entry = new PrescriptionOverride(Guid.NewGuid(), sale.Id, medicineId, actorUserId, reason, now);
            dbContext.PrescriptionOverrides.Add(entry);
            AddAudit(actorUserId, "prescription.warning_overridden", sale.Id, entry.Reason, now);
        }

        var today = DateOnly.FromDateTime(now);
        long saleTotal = 0;
        string? currency = null;
        foreach (var item in items)
        {
            var batches = await (from batch in dbContext.MedicineBatches
                                 join purchaseItem in dbContext.PurchaseItems on batch.Id equals purchaseItem.BatchId
                                 where batch.MedicineId == item.MedicineId && batch.ExpiryDate > today
                                 orderby batch.ExpiryDate, batch.CreatedAtUtc
                                 select new { Batch = batch, purchaseItem.UnitCostMinor }).ToListAsync(cancellationToken);
            var remaining = item.Quantity;
            long lineTotal = 0;
            foreach (var candidate in batches)
            {
                var onHand = await dbContext.StockMovements.Where(movement => movement.BatchId == candidate.Batch.Id).SumAsync(movement => movement.QuantityDelta, cancellationToken);
                var reserved = await (from allocation in dbContext.SaleItemAllocations
                                      join saleItem in dbContext.SaleItems on allocation.SaleItemId equals saleItem.Id
                                      join otherSale in dbContext.Sales on saleItem.SaleId equals otherSale.Id
                                      where allocation.BatchId == candidate.Batch.Id && otherSale.Status == SaleStatuses.Submitted
                                      select allocation.Quantity).SumAsync(cancellationToken);
                var available = onHand - reserved;
                if (available <= 0) continue;
                var allocated = Math.Min(available, remaining);
                currency ??= candidate.Batch.Currency;
                if (!string.Equals(currency, candidate.Batch.Currency, StringComparison.Ordinal)) throw new InvalidOperationException("A sale cannot mix currencies.");
                var allocatedEntry = new SaleItemAllocation(Guid.NewGuid(), item.Id, candidate.Batch.Id, allocated, candidate.Batch.SellingPriceMinor, candidate.UnitCostMinor);
                dbContext.SaleItemAllocations.Add(allocatedEntry);
                lineTotal = checked(lineTotal + allocatedEntry.LineTotalMinor);
                remaining -= allocated;
                if (remaining == 0) break;
            }

            if (remaining > 0) throw new InvalidOperationException($"Insufficient unexpired stock for {item.MedicineNameSnapshot}.");
            item.Price(lineTotal);
            saleTotal = checked(saleTotal + lineTotal);
        }

        sale.Submit(saleTotal, currency ?? "ETB", now);
        AddAudit(actorUserId, "sale.submitted", sale.Id, null, now);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.SerializationFailure)
        {
            throw new InvalidOperationException("Stock changed while the sale was submitted. Review the quantities and try again.", exception);
        }
        return await GetSummaryAsync(sale.Id, cancellationToken);
    }

    public async Task<IReadOnlyCollection<SaleSummary>> ListMyDraftsAsync(Guid actorUserId, bool isAdmin, CancellationToken cancellationToken)
    {
        var ids = await dbContext.Sales.AsNoTracking().Where(item => item.Status == SaleStatuses.Draft && (isAdmin || item.PharmacistUserId == actorUserId))
            .OrderByDescending(item => item.CreatedAtUtc).Select(item => item.Id).Take(100).ToListAsync(cancellationToken);
        return await SummariesAsync(ids, cancellationToken);
    }

    public async Task<IReadOnlyCollection<SaleSummary>> ListCashierQueueAsync(CancellationToken cancellationToken)
    {
        var ids = await dbContext.Sales.AsNoTracking().Where(item => item.Status == SaleStatuses.Submitted)
            .OrderBy(item => item.SubmittedAtUtc).Select(item => item.Id).Take(100).ToListAsync(cancellationToken);
        return await SummariesAsync(ids, cancellationToken);
    }

    private async Task<SaleSummary> GetSummaryAsync(Guid id, CancellationToken cancellationToken) =>
        (await SummariesAsync([id], cancellationToken)).Single();

    private async Task<IReadOnlyCollection<SaleSummary>> SummariesAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken)
    {
        var headers = await (from sale in dbContext.Sales.AsNoTracking()
                             join user in dbContext.Users on sale.PharmacistUserId equals user.Id
                             join patient in dbContext.Patients on sale.PatientId equals patient.Id into patients
                             from patient in patients.DefaultIfEmpty()
                             where ids.Contains(sale.Id)
                             select new { Sale = sale, user.FullName, PatientName = patient == null ? null : patient.FullName }).ToListAsync(cancellationToken);
        var lines = await dbContext.SaleItems.AsNoTracking().Where(item => ids.Contains(item.SaleId)).OrderBy(item => item.MedicineNameSnapshot).ToListAsync(cancellationToken);
        return headers.Select(row => new SaleSummary(row.Sale.Id, row.Sale.Status, row.Sale.PharmacistUserId, row.FullName,
            row.Sale.PatientId, row.PatientName, row.Sale.PrescriptionId, row.Sale.CreatedAtUtc, row.Sale.SubmittedAtUtc,
            row.Sale.TotalMinor, row.Sale.Currency, lines.Where(item => item.SaleId == row.Sale.Id)
                .Select(item => new SaleItemSummary(item.Id, item.MedicineId, item.MedicineNameSnapshot, item.Quantity, item.LineTotalMinor)).ToArray())).ToArray();
    }

    private void AddAudit(Guid actor, string action, Guid saleId, string? reason, DateTime now) =>
        dbContext.AuditEvents.Add(new AuditEvent(Guid.NewGuid(), actor, action, "Sale", saleId.ToString(), reason, now));
}
