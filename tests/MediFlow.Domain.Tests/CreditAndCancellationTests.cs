using MediFlow.Domain.Sales;

namespace MediFlow.Domain.Tests;

public sealed class CreditAndCancellationTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CancellationPreservesHistoryAndPreventsPayment(bool submitted)
    {
        var actor = Guid.NewGuid();
        var sale = new Sale(Guid.NewGuid(), actor, null, null, DateTime.UtcNow);
        if (submitted) sale.Submit(100, "ETB", DateTime.UtcNow);
        sale.Cancel(actor, "Customer changed their mind", DateTime.UtcNow);
        Assert.Equal(SaleStatuses.Cancelled, sale.Status);
        Assert.Equal(actor, sale.CancelledByUserId);
        Assert.Equal("Customer changed their mind", sale.CancellationReason);
        Assert.Throws<InvalidOperationException>(() => sale.Complete(actor, "MF-1", Guid.NewGuid(), DateTime.UtcNow));
    }
    [Fact]
    public void CompletedSalesCannotBeCancelled()
    {
        var actor = Guid.NewGuid();
        var sale = new Sale(Guid.NewGuid(), actor, null, null, DateTime.UtcNow);
        sale.Submit(100, "ETB", DateTime.UtcNow);
        sale.Complete(actor, "MF-1", Guid.NewGuid(), DateTime.UtcNow);
        Assert.Throws<InvalidOperationException>(() => sale.Cancel(actor, "Wrong sale selected", DateTime.UtcNow));
    }
    [Theory]
    [InlineData(0, "Cash", null)]
    [InlineData(-100, "Cash", null)]
    [InlineData(100, "CustomerCredit", "new debt")]
    [InlineData(100, "Card", null)]
    public void RepaymentRejectsInvalidAmountsAndMethods(long amount, string method, string? reference)
    {
        Assert.ThrowsAny<ArgumentException>(() => new CreditRepayment(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), amount,
            method, "ETB", reference, Guid.NewGuid(), DateTime.UtcNow));
    }
}
