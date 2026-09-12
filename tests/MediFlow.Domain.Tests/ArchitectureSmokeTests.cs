using MediFlow.Domain;

namespace MediFlow.Domain.Tests;

public sealed class ArchitectureSmokeTests
{
    [Fact]
    public void DomainAssemblyHasExpectedName()
    {
        Assert.Equal("MediFlow.Domain", typeof(AssemblyMarker).Assembly.GetName().Name);
    }
}

