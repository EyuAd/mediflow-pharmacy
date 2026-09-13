namespace MediFlow.Domain.Sales;

public static class PaymentMethods
{
    public const string Cash = "Cash";
    public const string Card = "Card";
    public const string BankTransfer = "BankTransfer";
    public const string MobilePayment = "MobilePayment";
    public const string CustomerCredit = "CustomerCredit";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Cash, Card, BankTransfer, MobilePayment, CustomerCredit,
    };
}

public sealed class Payment
{
    private Payment() { }

    public Payment(Guid id, Guid saleId, string method, long amountMinor, string currency, string? reference, Guid receivedByUserId, DateTime receivedAtUtc)
    {
        if (id == Guid.Empty || saleId == Guid.Empty || receivedByUserId == Guid.Empty) throw new ArgumentException("Payment identity is incomplete.");
        if (!PaymentMethods.All.Contains(method)) throw new ArgumentException("Payment method is not supported.", nameof(method));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amountMinor);
        if (currency?.Length != 3) throw new ArgumentException("Currency must be an ISO three-letter code.", nameof(currency));
        var trimmedReference = string.IsNullOrWhiteSpace(reference) ? null : reference.Trim();
        if (trimmedReference?.Length > 120) throw new ArgumentException("Payment reference cannot exceed 120 characters.", nameof(reference));
        Id = id;
        SaleId = saleId;
        Method = method;
        AmountMinor = amountMinor;
        Currency = currency.ToUpperInvariant();
        Reference = trimmedReference;
        ReceivedByUserId = receivedByUserId;
        ReceivedAtUtc = receivedAtUtc.Kind == DateTimeKind.Utc ? receivedAtUtc : receivedAtUtc.ToUniversalTime();
    }

    public Guid Id { get; private set; }
    public Guid SaleId { get; private set; }
    public string Method { get; private set; } = string.Empty;
    public long AmountMinor { get; private set; }
    public string Currency { get; private set; } = string.Empty;
    public string? Reference { get; private set; }
    public Guid ReceivedByUserId { get; private set; }
    public DateTime ReceivedAtUtc { get; private set; }
}
