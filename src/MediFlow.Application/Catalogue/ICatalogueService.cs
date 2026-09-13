namespace MediFlow.Application.Catalogue;

public interface ICatalogueService
{
    Task<IReadOnlyCollection<CategorySummary>> ListCategoriesAsync(bool includeInactive, CancellationToken cancellationToken);

    Task<CategorySummary> CreateCategoryAsync(CreateCategoryRequest request, Guid actorUserId, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<MedicineSummary>> ListMedicinesAsync(string? search, bool includeInactive, CancellationToken cancellationToken);

    Task<MedicineSummary> CreateMedicineAsync(SaveMedicineRequest request, Guid actorUserId, CancellationToken cancellationToken);

    Task<MedicineSummary> UpdateMedicineAsync(Guid medicineId, SaveMedicineRequest request, Guid actorUserId, CancellationToken cancellationToken);

    Task SetMedicineActiveAsync(Guid medicineId, bool isActive, Guid actorUserId, CancellationToken cancellationToken);
}
