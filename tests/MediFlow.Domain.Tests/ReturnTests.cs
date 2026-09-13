using MediFlow.Domain.Returns;

namespace MediFlow.Domain.Tests;

public sealed class ReturnTests
{
    [Fact]
    public void ApprovedReturnCanBeCompletedOnlyOnce()
    {
        var saleReturn = new SaleReturn(Guid.NewGuid(), Guid.NewGuid(), "Customer returned sealed medicine", 2_500, "ETB", Guid.NewGuid(), DateTime.UtcNow);
        saleReturn.Complete(Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow);

        Assert.Equal(ReturnStatuses.Completed, saleReturn.Status);
        Assert.Throws<InvalidOperationException>(() => saleReturn.Complete(Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow));
    }

    [Fact]
    public void ReturnRequiresReason()
    {
        Assert.Throws<ArgumentException>(() => new SaleReturn(
            Guid.NewGuid(), Guid.NewGuid(), "", 2_500, "ETB", Guid.NewGuid(), DateTime.UtcNow));
    }
}
