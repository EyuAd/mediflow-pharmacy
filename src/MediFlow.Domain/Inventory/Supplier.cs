namespace MediFlow.Domain.Inventory;

public sealed class Supplier
{
    private Supplier() { }

    public Supplier(Guid id, string name, string? phone, string? address, DateTime createdAtUtc)
    {
        if (id == Guid.Empty) throw new ArgumentException("Supplier ID is required.", nameof(id));
        Id = id;
        SetDetails(name, phone, address);
        IsActive = true;
        CreatedAtUtc = createdAtUtc.Kind == DateTimeKind.Utc ? createdAtUtc : createdAtUtc.ToUniversalTime();
    }

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string NormalizedName { get; private set; } = string.Empty;
    public string? Phone { get; private set; }
    public string? Address { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    public void SetDetails(string name, string? phone, string? address)
    {
        var trimmedName = name?.Trim() ?? string.Empty;
        if (trimmedName.Length is < 2 or > 160) throw new ArgumentException("Supplier name must contain 2 to 160 characters.", nameof(name));
        var trimmedPhone = Optional(phone, 40, "Phone");
        var trimmedAddress = Optional(address, 500, "Address");
        Name = trimmedName;
        NormalizedName = trimmedName.ToUpperInvariant();
        Phone = trimmedPhone;
        Address = trimmedAddress;
    }

    public void SetActive(bool isActive) => IsActive = isActive;

    private static string? Optional(string? value, int maximum, string field)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var trimmed = value.Trim();
        if (trimmed.Length > maximum) throw new ArgumentException($"{field} cannot exceed {maximum} characters.");
        return trimmed;
    }
}
