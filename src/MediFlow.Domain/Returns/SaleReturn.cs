namespace MediFlow.Domain.Returns;

public static class ReturnStatuses
{
    public const string Approved = "Approved";
    public const string Completed = "Completed";
}

public sealed class SaleReturn
{
    private SaleReturn() { }

    public SaleReturn(Guid id, Guid saleId, string reason, long refundTotalMinor, string currency, Guid approvedByUserId, DateTime approvedAtUtc)
    {
        if (id == Guid.Empty || saleId == Guid.Empty || approvedByUserId == Guid.Empty) throw new ArgumentException("Return identity is incomplete.");
        var trimmed = reason?.Trim() ?? string.Empty;
        if (trimmed.Length is < 3 or > 1000) throw new ArgumentException("Return reason must contain 3 to 1000 characters.", nameof(reason));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(refundTotalMinor);
        if (currency?.Length != 3) throw new ArgumentException("Currency must be an ISO three-letter code.", nameof(currency));
        Id = id; SaleId = saleId; Reason = trimmed; RefundTotalMinor = refundTotalMinor; Currency = currency.ToUpperInvariant();
        ApprovedByUserId = approvedByUserId; ApprovedAtUtc = Utc(approvedAtUtc); Status = ReturnStatuses.Approved;
    }

    public Guid Id { get; private set; }
    public Guid SaleId { get; private set; }
    public string Status { get; private set; } = string.Empty;
    public string Reason { get; private set; } = string.Empty;
    public long RefundTotalMinor { get; private set; }
    public string Currency { get; private set; } = string.Empty;
    public Guid ApprovedByUserId { get; private set; }
    public DateTime ApprovedAtUtc { get; private set; }
    public Guid? ExecutedByUserId { get; private set; }
    public DateTime? ExecutedAtUtc { get; private set; }
    public Guid? CompletionKey { get; private set; }

    public void Complete(Guid executedByUserId, Guid completionKey, DateTime executedAtUtc)
    {
        if (Status != ReturnStatuses.Approved) throw new InvalidOperationException("Only an approved return can be executed.");
        if (executedByUserId == Guid.Empty || completionKey == Guid.Empty) throw new ArgumentException("Return completion identity is incomplete.");
        ExecutedByUserId = executedByUserId; CompletionKey = completionKey; ExecutedAtUtc = Utc(executedAtUtc); Status = ReturnStatuses.Completed;
    }

    private static DateTime Utc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : value.ToUniversalTime();
}
