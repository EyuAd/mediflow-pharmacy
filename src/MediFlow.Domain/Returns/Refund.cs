using MediFlow.Domain.Sales;

namespace MediFlow.Domain.Returns;

public sealed class Refund
{
    private Refund() { }
    public Refund(Guid id, Guid returnId, string method, long amountMinor, string currency, string? reference, Guid executedByUserId, DateTime occurredAtUtc)
    {
        if (id == Guid.Empty || returnId == Guid.Empty || executedByUserId == Guid.Empty) throw new ArgumentException("Refund identity is incomplete.");
        if (!PaymentMethods.All.Contains(method)) throw new ArgumentException("Refund method is not supported.", nameof(method));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amountMinor);
        if (currency?.Length != 3) throw new ArgumentException("Currency must be an ISO three-letter code.", nameof(currency));
        var trimmed = string.IsNullOrWhiteSpace(reference) ? null : reference.Trim();
        if (trimmed?.Length > 120) throw new ArgumentException("Refund reference cannot exceed 120 characters.", nameof(reference));
        Id = id; ReturnId = returnId; Method = method; AmountMinor = amountMinor; Currency = currency.ToUpperInvariant(); Reference = trimmed;
        ExecutedByUserId = executedByUserId; OccurredAtUtc = occurredAtUtc.Kind == DateTimeKind.Utc ? occurredAtUtc : occurredAtUtc.ToUniversalTime();
    }
    public Guid Id { get; private set; }
    public Guid ReturnId { get; private set; }
    public string Method { get; private set; } = string.Empty;
    public long AmountMinor { get; private set; }
    public string Currency { get; private set; } = string.Empty;
    public string? Reference { get; private set; }
    public Guid ExecutedByUserId { get; private set; }
    public DateTime OccurredAtUtc { get; private set; }
}
