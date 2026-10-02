namespace MediFlow.Application.Catalogue;

public sealed record CategorySummary(Guid Id, string Name, string? Description, bool IsActive);

public sealed record CreateCategoryRequest(string Name, string? Description);

public sealed record MedicineSummary(
    Guid Id,
    Guid CategoryId,
    string CategoryName,
    string Name,
    string? GenericName,
    string? Strength,
    string DosageForm,
    string SellingUnit,
    bool RequiresPrescription,
    decimal ReorderLevel,
    string? Barcode,
    bool IsActive,
    string ProductKind = "Medicine", string? Brand = null, string? Size = null, string? Shade = null);

public sealed record SaveMedicineRequest(
    Guid CategoryId,
    string Name,
    string? GenericName,
    string? Strength,
    string DosageForm,
    string SellingUnit,
    bool RequiresPrescription,
    decimal ReorderLevel,
    string? Barcode = null,
    string ProductKind = "Medicine", string? Brand = null, string? Size = null, string? Shade = null);
