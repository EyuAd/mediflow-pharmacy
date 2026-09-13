namespace MediFlow.Domain.Sales;

public static class SaleStatuses
{
    public const string Draft = "Draft";
    public const string Submitted = "Submitted";
}

public sealed class Sale
{
    private Sale() { }

    public Sale(Guid id, Guid pharmacistUserId, Guid? patientId, Guid? prescriptionId, DateTime createdAtUtc)
    {
        if (id == Guid.Empty || pharmacistUserId == Guid.Empty) throw new ArgumentException("Sale identity is incomplete.");
        Id = id;
        PharmacistUserId = pharmacistUserId;
        PatientId = patientId;
        PrescriptionId = prescriptionId;
        Status = SaleStatuses.Draft;
        Currency = "ETB";
        CreatedAtUtc = Utc(createdAtUtc);
    }

    public Guid Id { get; private set; }
    public Guid PharmacistUserId { get; private set; }
    public Guid? PatientId { get; private set; }
    public Guid? PrescriptionId { get; private set; }
    public string Status { get; private set; } = string.Empty;
    public long TotalMinor { get; private set; }
    public string Currency { get; private set; } = string.Empty;
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? SubmittedAtUtc { get; private set; }

    public void Submit(long totalMinor, string currency, DateTime submittedAtUtc)
    {
        if (Status != SaleStatuses.Draft) throw new InvalidOperationException("Only a draft sale can be submitted.");
        ArgumentOutOfRangeException.ThrowIfNegative(totalMinor);
        if (currency?.Length != 3) throw new ArgumentException("Currency must be an ISO three-letter code.", nameof(currency));
        TotalMinor = totalMinor;
        Currency = currency.ToUpperInvariant();
        SubmittedAtUtc = Utc(submittedAtUtc);
        Status = SaleStatuses.Submitted;
    }

    private static DateTime Utc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : value.ToUniversalTime();
}
