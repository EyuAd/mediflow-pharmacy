using MediFlow.Application.Catalogue;
using MediFlow.Domain.Auditing;
using MediFlow.Domain.Catalogue;
using MediFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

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
                (item.GenericName != null && EF.Functions.ILike(item.GenericName, $"%{term}%")));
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
                item.IsActive))
            .ToListAsync(cancellationToken);
    }

    public async Task<MedicineSummary> CreateMedicineAsync(SaveMedicineRequest request, Guid actorUserId, CancellationToken cancellationToken)
    {
        var category = await ActiveCategoryAsync(request.CategoryId, cancellationToken);
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var medicine = NewMedicine(request, utcNow);
        dbContext.Medicines.Add(medicine);
        AddAudit(actorUserId, "medicine.created", "Medicine", medicine.Id, utcNow);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToSummary(medicine, category.Name);
    }

    public async Task<MedicineSummary> UpdateMedicineAsync(Guid medicineId, SaveMedicineRequest request, Guid actorUserId, CancellationToken cancellationToken)
    {
        var medicine = await dbContext.Medicines.SingleOrDefaultAsync(item => item.Id == medicineId, cancellationToken)
            ?? throw new KeyNotFoundException("Medicine was not found.");
        var category = await ActiveCategoryAsync(request.CategoryId, cancellationToken);
        medicine.SetDetails(request.Name, request.GenericName, request.Strength, request.DosageForm, request.SellingUnit, request.RequiresPrescription, request.ReorderLevel);
        medicine.ChangeCategory(request.CategoryId);
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        AddAudit(actorUserId, "medicine.updated", "Medicine", medicine.Id, utcNow);
        await dbContext.SaveChangesAsync(cancellationToken);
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
        request.DosageForm, request.SellingUnit, request.RequiresPrescription, request.ReorderLevel, utcNow);

    private static MedicineSummary ToSummary(Medicine item, string categoryName) => new(
        item.Id, item.CategoryId, categoryName, item.Name, item.GenericName, item.Strength,
        item.DosageForm, item.SellingUnit, item.RequiresPrescription, item.ReorderLevel, item.IsActive);

    private void AddAudit(Guid actorUserId, string action, string entityType, Guid entityId, DateTime utcNow)
    {
        dbContext.AuditEvents.Add(new AuditEvent(Guid.NewGuid(), actorUserId, action, entityType, entityId.ToString(), null, utcNow));
    }
}
