using MediFlow.Application.Inventory;
using MediFlow.Domain.Auditing;
using MediFlow.Domain.Inventory;
using MediFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MediFlow.Infrastructure.Inventory;

public sealed class InventoryService(MediFlowDbContext dbContext, TimeProvider timeProvider) : IInventoryService
{
    private const string Currency = "ETB";

    public async Task<IReadOnlyCollection<SupplierSummary>> ListSuppliersAsync(bool includeInactive, CancellationToken cancellationToken)
    {
        return await dbContext.Suppliers.AsNoTracking()
            .Where(item => includeInactive || item.IsActive)
            .OrderBy(item => item.Name)
            .Select(item => new SupplierSummary(item.Id, item.Name, item.Phone, item.Address, item.IsActive))
            .ToListAsync(cancellationToken);
    }

    public async Task<SupplierSummary> CreateSupplierAsync(CreateSupplierRequest request, Guid actorUserId, CancellationToken cancellationToken)
    {
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var supplier = new Supplier(Guid.NewGuid(), request.Name, request.Phone, request.Address, utcNow);
        if (await dbContext.Suppliers.AnyAsync(item => item.NormalizedName == supplier.NormalizedName, cancellationToken))
        {
            throw new InvalidOperationException("A supplier with this name already exists.");
        }

        dbContext.Suppliers.Add(supplier);
        AddAudit(actorUserId, "supplier.created", "Supplier", supplier.Id, utcNow);
        await dbContext.SaveChangesAsync(cancellationToken);
        return new SupplierSummary(supplier.Id, supplier.Name, supplier.Phone, supplier.Address, supplier.IsActive);
    }

    public async Task<PurchaseSummary> ReceivePurchaseAsync(ReceivePurchaseRequest request, Guid actorUserId, CancellationToken cancellationToken)
    {
        if (request.Items.Count is < 1 or > 100)
        {
            throw new ArgumentException("A purchase must contain 1 to 100 items.");
        }

        var supplier = await dbContext.Suppliers.SingleOrDefaultAsync(item => item.Id == request.SupplierId && item.IsActive, cancellationToken)
            ?? throw new ArgumentException("Select an active supplier.");
        var medicineIds = request.Items.Select(item => item.MedicineId).Distinct().ToArray();
        var medicines = await dbContext.Medicines.AsNoTracking()
            .Where(item => medicineIds.Contains(item.Id) && item.IsActive)
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        if (medicines.Count != medicineIds.Length)
        {
            throw new ArgumentException("Every purchase item must reference an active medicine.");
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var today = DateOnly.FromDateTime(utcNow);
        var lineValues = request.Items.Select(item => ValidateLine(item, today)).ToArray();
        var totalCost = lineValues.Aggregate(0L, (total, line) => checked(total + line.LineCostMinor));
        var purchaseId = Guid.NewGuid();
        var purchase = new Purchase(purchaseId, supplier.Id, actorUserId, request.InvoiceNumber, utcNow, totalCost, Currency);

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        dbContext.Purchases.Add(purchase);
        foreach (var line in lineValues)
        {
            var medicine = medicines[line.Request.MedicineId];
            var batch = new MedicineBatch(Guid.NewGuid(), medicine.Id, line.Request.BatchNumber, line.Request.ExpiryDate, line.Request.SellingPriceMinor, Currency, utcNow);
            var purchaseItem = new PurchaseItem(Guid.NewGuid(), purchaseId, medicine.Id, batch.Id, medicine.Name, line.Request.Quantity, line.Request.UnitCostMinor);
            var movement = new StockMovement(Guid.NewGuid(), batch.Id, line.Request.Quantity, "PurchaseReceipt", "PurchaseItem", purchaseItem.Id, actorUserId, utcNow);
            dbContext.MedicineBatches.Add(batch);
            dbContext.PurchaseItems.Add(purchaseItem);
            dbContext.StockMovements.Add(movement);
        }

        AddAudit(actorUserId, "purchase.received", "Purchase", purchaseId, utcNow);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new PurchaseSummary(purchase.Id, supplier.Name, purchase.InvoiceNumber, purchase.ReceivedAtUtc, purchase.TotalCostMinor, purchase.Currency, request.Items.Count);
    }

    public async Task<IReadOnlyCollection<PurchaseSummary>> ListPurchasesAsync(CancellationToken cancellationToken)
    {
        return await dbContext.Purchases.AsNoTracking()
            .OrderByDescending(item => item.ReceivedAtUtc)
            .Take(100)
            .Select(item => new PurchaseSummary(item.Id, item.Supplier.Name, item.InvoiceNumber, item.ReceivedAtUtc, item.TotalCostMinor, item.Currency, dbContext.PurchaseItems.Count(line => line.PurchaseId == item.Id)))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<BatchStockSummary>> ListBatchStockAsync(CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var soon = today.AddDays(90);
        return await dbContext.MedicineBatches.AsNoTracking()
            .OrderBy(item => item.ExpiryDate)
            .Select(item => new BatchStockSummary(
                item.Id,
                item.MedicineId,
                item.Medicine.Name,
                item.Medicine.Strength,
                item.BatchNumber,
                item.ExpiryDate,
                dbContext.StockMovements.Where(movement => movement.BatchId == item.Id).Sum(movement => movement.QuantityDelta),
                item.SellingPriceMinor,
                item.Currency,
                item.ExpiryDate < today,
                item.ExpiryDate >= today && item.ExpiryDate <= soon))
            .ToListAsync(cancellationToken);
    }

    private static ValidatedLine ValidateLine(ReceivePurchaseItemRequest item, DateOnly today)
    {
        if (item.Quantity <= 0) throw new ArgumentException("Received quantity must be greater than zero.");
        if (item.UnitCostMinor < 0) throw new ArgumentException("Unit cost cannot be negative.");
        if (item.SellingPriceMinor < 0) throw new ArgumentException("Selling price cannot be negative.");
        if (item.ExpiryDate <= today) throw new ArgumentException("Expired medicines cannot be received into saleable stock.");
        var lineCost = checked((long)decimal.Round(item.Quantity * item.UnitCostMinor, 0, MidpointRounding.AwayFromZero));
        return new ValidatedLine(item, lineCost);
    }

    private void AddAudit(Guid actorUserId, string action, string entityType, Guid entityId, DateTime utcNow)
    {
        dbContext.AuditEvents.Add(new AuditEvent(Guid.NewGuid(), actorUserId, action, entityType, entityId.ToString(), null, utcNow));
    }

    private sealed record ValidatedLine(ReceivePurchaseItemRequest Request, long LineCostMinor);
}
