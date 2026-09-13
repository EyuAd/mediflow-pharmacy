namespace MediFlow.Domain.Sales;

public sealed class PrescriptionOverride
{
    private PrescriptionOverride() { }

    public PrescriptionOverride(Guid id, Guid saleId, Guid medicineId, Guid pharmacistUserId, string reason, DateTime occurredAtUtc)
    {
        var trimmed = reason?.Trim() ?? string.Empty;
        if (id == Guid.Empty || saleId == Guid.Empty || medicineId == Guid.Empty || pharmacistUserId == Guid.Empty) throw new ArgumentException("Override identity is incomplete.");
        if (trimmed.Length is < 3 or > 1000) throw new ArgumentException("Override reason must contain 3 to 1000 characters.", nameof(reason));
        Id = id;
        SaleId = saleId;
        MedicineId = medicineId;
        PharmacistUserId = pharmacistUserId;
        Reason = trimmed;
        OccurredAtUtc = occurredAtUtc.Kind == DateTimeKind.Utc ? occurredAtUtc : occurredAtUtc.ToUniversalTime();
    }

    public Guid Id { get; private set; }
    public Guid SaleId { get; private set; }
    public Guid MedicineId { get; private set; }
    public Guid PharmacistUserId { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public DateTime OccurredAtUtc { get; private set; }
}
