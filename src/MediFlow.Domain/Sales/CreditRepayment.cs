namespace MediFlow.Domain.Sales;

public sealed class CreditRepayment
{
    private CreditRepayment() { }
    public CreditRepayment(Guid id, Guid saleId, Guid idempotencyKey, long amountMinor, string method,
        string currency, string? reference, Guid actorUserId, DateTime now)
    {
        if (id == Guid.Empty || saleId == Guid.Empty || idempotencyKey == Guid.Empty || actorUserId == Guid.Empty)
            throw new ArgumentException("Repayment identity is incomplete.");
        if (!PaymentMethods.All.Contains(method) || method == PaymentMethods.CustomerCredit)
            throw new ArgumentException("Choose cash, card, bank transfer, or mobile payment.");
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amountMinor);
        var value = string.IsNullOrWhiteSpace(reference) ? null : reference.Trim();
        if (value?.Length > 120 || (method != PaymentMethods.Cash && value is null))
            throw new ArgumentException("Non-cash repayments require a reference of up to 120 characters.");
        if (currency.Length != 3) throw new ArgumentException("Invalid currency.");
        Id = id; SaleId = saleId; IdempotencyKey = idempotencyKey; AmountMinor = amountMinor;
        Method = method; Currency = currency; Reference = value; ReceivedByUserId = actorUserId;
        ReceivedAtUtc = now.Kind == DateTimeKind.Utc ? now : now.ToUniversalTime();
    }
    public Guid Id { get; private set; }
    public Guid SaleId { get; private set; }
    public Guid IdempotencyKey { get; private set; }
    public long AmountMinor { get; private set; }
    public string Method { get; private set; } = string.Empty;
    public string Currency { get; private set; } = string.Empty;
    public string? Reference { get; private set; }
    public Guid ReceivedByUserId { get; private set; }
    public DateTime ReceivedAtUtc { get; private set; }
}
