namespace MediFlow.Domain.Sales;

public static class SaleStatuses
{
    public const string Draft = "Draft";
    public const string Submitted = "Submitted";
    public const string Completed = "Completed";
    public const string Cancelled = "Cancelled";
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
    public Guid? CashierUserId { get; private set; }
    public string? ReceiptNumber { get; private set; }
    public Guid? CompletionKey { get; private set; }
    public DateTime? CompletedAtUtc { get; private set; }
    public string? CancellationReason { get; private set; }
    public Guid? CancelledByUserId { get; private set; }
    public DateTime? CancelledAtUtc { get; private set; }

    public void Cancel(Guid actorUserId, string reason, DateTime now)
    {
        if (Status is not (SaleStatuses.Draft or SaleStatuses.Submitted))
            throw new InvalidOperationException("Only an unpaid sale can be cancelled.");
        if (actorUserId == Guid.Empty) throw new ArgumentException("An employee is required.");
        var value = reason?.Trim() ?? string.Empty;
        if (value.Length is < 5 or > 500) throw new ArgumentException("Provide a cancellation reason of 5 to 500 characters.");
        CancellationReason = value;
        CancelledByUserId = actorUserId;
        CancelledAtUtc = Utc(now);
        Status = SaleStatuses.Cancelled;
    }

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

    public void Complete(Guid cashierUserId, string receiptNumber, Guid completionKey, DateTime completedAtUtc)
    {
        if (Status != SaleStatuses.Submitted) throw new InvalidOperationException("Only a submitted sale can be completed.");
        if (cashierUserId == Guid.Empty || completionKey == Guid.Empty) throw new ArgumentException("Payment completion identity is incomplete.");
        var receipt = receiptNumber?.Trim() ?? string.Empty;
        if (receipt.Length is < 1 or > 40) throw new ArgumentException("Receipt number is invalid.", nameof(receiptNumber));
        CashierUserId = cashierUserId;
        ReceiptNumber = receipt;
        CompletionKey = completionKey;
        CompletedAtUtc = Utc(completedAtUtc);
        Status = SaleStatuses.Completed;
    }

    private static DateTime Utc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : value.ToUniversalTime();
}
