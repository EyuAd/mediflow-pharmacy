using MediFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MediFlow.Api.IntegrationTests;

public sealed class MigrationDiscoveryTests
{
    [Fact]
    public void CatalogueMigrationIsDiscoverable()
    {
        var options = new DbContextOptionsBuilder<MediFlowDbContext>()
            .UseNpgsql("Host=localhost;Database=mediflow_migration_test;Username=test")
            .Options;
        using var dbContext = new MediFlowDbContext(options);

        Assert.Contains("20260913090000_CatalogueFoundation", dbContext.Database.GetMigrations());
        Assert.Contains(dbContext.Database.GetMigrations(), migration => migration.EndsWith("_InventoryReceiving", StringComparison.Ordinal));
        Assert.Contains(dbContext.Database.GetMigrations(), migration => migration.EndsWith("_ClinicalRecords", StringComparison.Ordinal));
        Assert.Contains(dbContext.Database.GetMigrations(), migration => migration.EndsWith("_SalesHandoff", StringComparison.Ordinal));
        Assert.Contains(dbContext.Database.GetMigrations(), migration => migration.EndsWith("_PaymentsAndReceipts", StringComparison.Ordinal));
        Assert.Contains(dbContext.Database.GetMigrations(), migration => migration.EndsWith("_StockAdjustments", StringComparison.Ordinal));
        Assert.Contains(dbContext.Database.GetMigrations(), migration => migration.EndsWith("_SaleReturns", StringComparison.Ordinal));
        Assert.Contains(dbContext.Database.GetMigrations(), migration => migration.EndsWith("_CreditRepaymentsAndSaleCancellation", StringComparison.Ordinal));
        Assert.Contains(dbContext.Database.GetMigrations(), migration => migration.EndsWith("_MedicineBarcodes", StringComparison.Ordinal));
    }
}
