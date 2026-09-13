namespace MediFlow.Domain.Catalogue;

public sealed class MedicineCategory
{
    private MedicineCategory()
    {
    }

    public MedicineCategory(Guid id, string name, string? description, DateTime createdAtUtc)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Category ID is required.", nameof(id));
        }

        Id = id;
        SetDetails(name, description);
        IsActive = true;
        CreatedAtUtc = EnsureUtc(createdAtUtc);
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string NormalizedName { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public bool IsActive { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public void SetDetails(string name, string? description)
    {
        var trimmedName = name?.Trim() ?? string.Empty;
        if (trimmedName.Length is < 2 or > 100)
        {
            throw new ArgumentException("Category name must contain 2 to 100 characters.", nameof(name));
        }

        var trimmedDescription = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (trimmedDescription?.Length > 500)
        {
            throw new ArgumentException("Category description cannot exceed 500 characters.", nameof(description));
        }

        Name = trimmedName;
        NormalizedName = trimmedName.ToUpperInvariant();
        Description = trimmedDescription;
    }

    public void SetActive(bool isActive) => IsActive = isActive;

    private static DateTime EnsureUtc(DateTime value) => value.Kind == DateTimeKind.Utc
        ? value
        : value.ToUniversalTime();
}
