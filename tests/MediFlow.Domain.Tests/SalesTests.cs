using MediFlow.Domain.Sales;

namespace MediFlow.Domain.Tests;

public sealed class SalesTests
{
    [Fact]
    public void DraftCanBeSubmittedOnlyOnce()
    {
        var sale = new Sale(Guid.NewGuid(), Guid.NewGuid(), null, null, DateTime.UtcNow);
        sale.Submit(2_500, "etb", DateTime.UtcNow);

        Assert.Equal(SaleStatuses.Submitted, sale.Status);
        Assert.Equal(2_500, sale.TotalMinor);
        Assert.Equal("ETB", sale.Currency);
        Assert.Throws<InvalidOperationException>(() => sale.Submit(2_500, "ETB", DateTime.UtcNow));
    }

    [Fact]
    public void AllocationCalculatesFractionalQuantityInMinorUnits()
    {
        var allocation = new SaleItemAllocation(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 2.5m, 1_250, 900);

        Assert.Equal(3_125, allocation.LineTotalMinor);
    }

    [Theory]
    [InlineData("")]
    [InlineData("no")]
    public void PrescriptionOverrideRequiresMeaningfulReason(string reason)
    {
        Assert.Throws<ArgumentException>(() => new PrescriptionOverride(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), reason, DateTime.UtcNow));
    }

    [Fact]
    public void SubmittedSaleCanBeCompletedOnlyOnce()
    {
        var sale = new Sale(Guid.NewGuid(), Guid.NewGuid(), null, null, DateTime.UtcNow);
        sale.Submit(1_500, "ETB", DateTime.UtcNow);
        sale.Complete(Guid.NewGuid(), "MF-20260913-000001", Guid.NewGuid(), DateTime.UtcNow);

        Assert.Equal(SaleStatuses.Completed, sale.Status);
        Assert.NotNull(sale.CompletedAtUtc);
        Assert.Throws<InvalidOperationException>(() => sale.Complete(
            Guid.NewGuid(), "MF-20260913-000002", Guid.NewGuid(), DateTime.UtcNow));
    }

    [Fact]
    public void PaymentRejectsUnsupportedMethod()
    {
        Assert.Throws<ArgumentException>(() => new Payment(
            Guid.NewGuid(), Guid.NewGuid(), "Cheque", 1_000, "ETB", null, Guid.NewGuid(), DateTime.UtcNow));
    }
}
