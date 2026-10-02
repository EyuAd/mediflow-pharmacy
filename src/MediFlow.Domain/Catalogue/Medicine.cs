namespace MediFlow.Domain.Catalogue;

public sealed class Medicine
{
    private Medicine()
    {
    }

    public Medicine(
        Guid id,
        Guid categoryId,
        string name,
        string? genericName,
        string? strength,
        string dosageForm,
        string sellingUnit,
        bool requiresPrescription,
        decimal reorderLevel,
        DateTime createdAtUtc,
        string? barcode = null,
        string productKind = "Medicine", string? brand = null, string? size = null, string? shade = null)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Medicine ID is required.", nameof(id));
        }

        if (categoryId == Guid.Empty)
        {
            throw new ArgumentException("Category is required.", nameof(categoryId));
        }

        Id = id;
        CategoryId = categoryId;
        SetDetails(name, genericName, strength, dosageForm, sellingUnit, requiresPrescription, reorderLevel, barcode);
        SetProductDetails(productKind, brand, size, shade);
        IsActive = true;
        CreatedAtUtc = createdAtUtc.Kind == DateTimeKind.Utc ? createdAtUtc : createdAtUtc.ToUniversalTime();
    }

    public Guid Id { get; private set; }

    public Guid CategoryId { get; private set; }

    public MedicineCategory Category { get; private set; } = null!;

    public string Name { get; private set; } = string.Empty;

    public string? GenericName { get; private set; }

    public string? Strength { get; private set; }

    public string DosageForm { get; private set; } = string.Empty;

    public string SellingUnit { get; private set; } = string.Empty;

    public bool RequiresPrescription { get; private set; }

    public string ProductKind { get; private set; } = "Medicine";
    public string? Brand { get; private set; }
    public string? Size { get; private set; }
    public string? Shade { get; private set; }

    public void SetProductDetails(string productKind, string? brand, string? size, string? shade)
    {
        if (productKind is not ("Medicine" or "Cosmetic"))
            throw new ArgumentException("Choose Medicine or Cosmetic as the product type.");
        if (productKind == "Cosmetic" && RequiresPrescription)
            throw new ArgumentException("Cosmetics cannot require a prescription.");
        ProductKind = productKind;
        Brand = Optional(brand, 160, "Brand");
        Size = Optional(size, 80, "Size");
        Shade = Optional(shade, 80, "Shade");
    }

    public decimal ReorderLevel { get; private set; }

    public string? Barcode { get; private set; }

    public bool IsActive { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public void SetDetails(
        string name,
        string? genericName,
        string? strength,
        string dosageForm,
        string sellingUnit,
        bool requiresPrescription,
        decimal reorderLevel,
        string? barcode = null)
    {
        if (ProductKind == "Cosmetic" && requiresPrescription)
            throw new ArgumentException("Cosmetics cannot require a prescription.");
        Name = Required(name, 2, 160, "Medicine name");
        GenericName = Optional(genericName, 160, "Generic name");
        Strength = Optional(strength, 80, "Strength");
        DosageForm = Required(dosageForm, 2, 80, "Dosage form");
        SellingUnit = Required(sellingUnit, 1, 40, "Selling unit");
        if (reorderLevel < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(reorderLevel), "Reorder level cannot be negative.");
        }

        RequiresPrescription = requiresPrescription;
        ReorderLevel = reorderLevel;
        Barcode = NormalizeBarcode(barcode);
    }

    public void SetActive(bool isActive) => IsActive = isActive;

    public void ChangeCategory(Guid categoryId)
    {
        if (categoryId == Guid.Empty)
        {
            throw new ArgumentException("Category is required.", nameof(categoryId));
        }

        CategoryId = categoryId;
    }

    private static string Required(string? value, int minimum, int maximum, string field)
    {
        var trimmed = value?.Trim() ?? string.Empty;
        if (trimmed.Length < minimum || trimmed.Length > maximum)
        {
            throw new ArgumentException($"{field} must contain {minimum} to {maximum} characters.");
        }

        return trimmed;
    }

    private static string? NormalizeBarcode(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var trimmed = value.Trim();
        if (trimmed.Length is < 4 or > 128)
            throw new ArgumentException("Barcode must contain 4 to 128 characters.", nameof(value));
        if (trimmed.Any(char.IsControl))
            throw new ArgumentException("Barcode cannot contain control characters.", nameof(value));
        return trimmed;
    }

    private static string? Optional(string? value, int maximum, string field)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        if (trimmed.Length > maximum)
        {
            throw new ArgumentException($"{field} cannot exceed {maximum} characters.");
        }

        return trimmed;
    }
}
