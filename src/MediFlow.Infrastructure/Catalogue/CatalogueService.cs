using MediFlow.Application.Catalogue;
using MediFlow.Domain.Auditing;
using MediFlow.Domain.Catalogue;
using MediFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace MediFlow.Infrastructure.Catalogue;

public sealed class CatalogueService(MediFlowDbContext dbContext, TimeProvider timeProvider) : ICatalogueService
{
    public async Task<IReadOnlyCollection<CategorySummary>> ListCategoriesAsync(bool includeInactive, CancellationToken cancellationToken)
    {
        return await dbContext.MedicineCategories
            .AsNoTracking()
            .Where(item => includeInactive || item.IsActive)
            .OrderBy(item => item.Name)
            .Select(item => new CategorySummary(item.Id, item.Name, item.Description, item.IsActive))
            .ToListAsync(cancellationToken);
    }

    public async Task<CategorySummary> CreateCategoryAsync(CreateCategoryRequest request, Guid actorUserId, CancellationToken cancellationToken)
    {
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var category = new MedicineCategory(Guid.NewGuid(), request.Name, request.Description, utcNow);
        if (await dbContext.MedicineCategories.AnyAsync(item => item.NormalizedName == category.NormalizedName, cancellationToken))
        {
            throw new InvalidOperationException("A category with this name already exists.");
        }

        dbContext.MedicineCategories.Add(category);
        AddAudit(actorUserId, "category.created", "MedicineCategory", category.Id, utcNow);
        await dbContext.SaveChangesAsync(cancellationToken);
        return new CategorySummary(category.Id, category.Name, category.Description, category.IsActive);
    }

    public async Task<IReadOnlyCollection<MedicineSummary>> ListMedicinesAsync(string? search, bool includeInactive, CancellationToken cancellationToken)
    {
        var query = dbContext.Medicines.AsNoTracking().Where(item => includeInactive || item.IsActive);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(item =>
                EF.Functions.ILike(item.Name, $"%{term}%") ||
                (item.GenericName != null && EF.Functions.ILike(item.GenericName, $"%{term}%")) ||
                (item.Barcode != null && item.Barcode == term) ||
                (item.Brand != null && EF.Functions.ILike(item.Brand, $"%{term}%")) ||
                (item.Shade != null && EF.Functions.ILike(item.Shade, $"%{term}%")));
        }

        return await query
            .OrderBy(item => item.Name)
            .Select(item => new MedicineSummary(
                item.Id,
                item.CategoryId,
                item.Category.Name,
                item.Name,
                item.GenericName,
                item.Strength,
                item.DosageForm,
                item.SellingUnit,
                item.RequiresPrescription,
                item.ReorderLevel,
                item.Barcode,
                item.IsActive, item.ProductKind, item.Brand, item.Size, item.Shade))
            .ToListAsync(cancellationToken);
    }

    public async Task<MedicineSummary> CreateMedicineAsync(SaveMedicineRequest request, Guid actorUserId, CancellationToken cancellationToken)
    {
        var category = await ActiveCategoryAsync(request.CategoryId, cancellationToken);
        await EnsureBarcodeAvailableAsync(request.Barcode, null, cancellationToken);
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var medicine = NewMedicine(request, utcNow);
        dbContext.Medicines.Add(medicine);
        AddAudit(actorUserId, "medicine.created", "Medicine", medicine.Id, utcNow);
        await SaveMedicineChangesAsync(cancellationToken);
        return ToSummary(medicine, category.Name);
    }

    public async Task<MedicineSummary> UpdateMedicineAsync(Guid medicineId, SaveMedicineRequest request, Guid actorUserId, CancellationToken cancellationToken)
    {
        var medicine = await dbContext.Medicines.SingleOrDefaultAsync(item => item.Id == medicineId, cancellationToken)
            ?? throw new KeyNotFoundException("Medicine was not found.");
        var category = await ActiveCategoryAsync(request.CategoryId, cancellationToken);
        await EnsureBarcodeAvailableAsync(request.Barcode, medicineId, cancellationToken);
        var previousBarcode = medicine.Barcode;
        if (medicine.ProductKind != request.ProductKind)
            throw new ArgumentException("Product type cannot be changed. Create a separate catalogue product instead.");
        medicine.SetDetails(request.Name, request.GenericName, request.Strength, request.DosageForm, request.SellingUnit, request.RequiresPrescription, request.ReorderLevel, request.Barcode);
        medicine.SetProductDetails(request.ProductKind, request.Brand, request.Size, request.Shade);
        medicine.ChangeCategory(request.CategoryId);
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        AddAudit(actorUserId, "medicine.updated", "Medicine", medicine.Id, utcNow);
        if (!string.Equals(previousBarcode, medicine.Barcode, StringComparison.Ordinal))
            dbContext.AuditEvents.Add(new AuditEvent(Guid.NewGuid(), actorUserId, "medicine.barcode_changed", "Medicine",
                medicine.Id.ToString(), medicine.Barcode is null ? "Barcode removed." : previousBarcode is null ? "Barcode assigned." : "Barcode changed.", utcNow));
        await SaveMedicineChangesAsync(cancellationToken);
        return ToSummary(medicine, category.Name);
    }

    public async Task SetMedicineActiveAsync(Guid medicineId, bool isActive, Guid actorUserId, CancellationToken cancellationToken)
    {
        var medicine = await dbContext.Medicines.SingleOrDefaultAsync(item => item.Id == medicineId, cancellationToken)
            ?? throw new KeyNotFoundException("Medicine was not found.");
        medicine.SetActive(isActive);
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        AddAudit(actorUserId, isActive ? "medicine.activated" : "medicine.deactivated", "Medicine", medicine.Id, utcNow);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<MedicineCategory> ActiveCategoryAsync(Guid categoryId, CancellationToken cancellationToken)
    {
        return await dbContext.MedicineCategories.SingleOrDefaultAsync(item => item.Id == categoryId && item.IsActive, cancellationToken)
            ?? throw new ArgumentException("Select an active medicine category.");
    }

    private static Medicine NewMedicine(SaveMedicineRequest request, DateTime utcNow) => new(
        Guid.NewGuid(), request.CategoryId, request.Name, request.GenericName, request.Strength,
        request.DosageForm, request.SellingUnit, request.RequiresPrescription, request.ReorderLevel, utcNow, request.Barcode,
        request.ProductKind, request.Brand, request.Size, request.Shade);

    private static MedicineSummary ToSummary(Medicine item, string categoryName) => new(
        item.Id, item.CategoryId, categoryName, item.Name, item.GenericName, item.Strength,
        item.DosageForm, item.SellingUnit, item.RequiresPrescription, item.ReorderLevel, item.Barcode, item.IsActive,
        item.ProductKind, item.Brand, item.Size, item.Shade);

    private async Task EnsureBarcodeAvailableAsync(string? barcode, Guid? medicineId, CancellationToken cancellationToken)
    {
        var normalized = string.IsNullOrWhiteSpace(barcode) ? null : barcode.Trim();
        if (normalized is null) return;
        if (await dbContext.Medicines.AnyAsync(item => item.Barcode == normalized && item.Id != medicineId, cancellationToken))
            throw new InvalidOperationException("This barcode is already assigned to another medicine.");
    }

    private async Task SaveMedicineChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "IX_medicines_Barcode" })
        {
            throw new InvalidOperationException("This barcode is already assigned to another medicine.", exception);
        }
    }

    private void AddAudit(Guid actorUserId, string action, string entityType, Guid entityId, DateTime utcNow)
    {
        dbContext.AuditEvents.Add(new AuditEvent(Guid.NewGuid(), actorUserId, action, entityType, entityId.ToString(), null, utcNow));
    }
}
