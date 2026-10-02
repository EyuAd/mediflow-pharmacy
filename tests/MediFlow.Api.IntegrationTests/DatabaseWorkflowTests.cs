using System.Diagnostics;
using MediFlow.Application.Backups;
using MediFlow.Application.Catalogue;
using MediFlow.Application.Sales;
using MediFlow.Domain.Catalogue;
using MediFlow.Domain.Clinical;
using MediFlow.Domain.Identity;
using MediFlow.Domain.Sales;
using MediFlow.Infrastructure.Backups;
using MediFlow.Infrastructure.Catalogue;
using MediFlow.Infrastructure.Identity;
using MediFlow.Infrastructure.Inventory;
using MediFlow.Infrastructure.Persistence;
using MediFlow.Infrastructure.Reports;
using MediFlow.Infrastructure.Returns;
using MediFlow.Infrastructure.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace MediFlow.Api.IntegrationTests;

public sealed class PostgreSqlFactAttribute : FactAttribute
{
    public PostgreSqlFactAttribute()
    {
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("MEDIFLOW_TEST_POSTGRES")))
            Skip = "Run scripts/test-database-workflows.ps1 for isolated PostgreSQL verification.";
    }
}

public sealed class DatabaseWorkflowTests : IAsyncLifetime
{
    private readonly string _name = "mediflow_verify_" + Guid.NewGuid().ToString("N");
    private string _connection = string.Empty;
    private string _adminConnection = string.Empty;
    private readonly Guid _admin = Guid.NewGuid();
    private readonly Guid _pharmacist = Guid.NewGuid();
    private readonly Guid _cashier = Guid.NewGuid();
    private readonly Guid _patient = Guid.NewGuid();
    private readonly Guid _medicine = Guid.NewGuid();
    private static readonly CancellationToken Ct = CancellationToken.None;

    public async Task InitializeAsync()
    {
        _adminConnection = Environment.GetEnvironmentVariable("MEDIFLOW_TEST_POSTGRES")!;
        var builder = new NpgsqlConnectionStringBuilder(_adminConnection);
        // This harness must target only the disposable local test cluster.
        if (builder.Host != "127.0.0.1" || builder.Username != "mediflow_test" || builder.Port == 5432)
            throw new InvalidOperationException("Use the isolated PostgreSQL test script.");
        await ExecuteAdminAsync($"CREATE DATABASE \"{_name}\"");
        builder.Database = _name;
        _connection = builder.ConnectionString;
        await using var db = Db();
        await db.Database.MigrateAsync();
        var roles = await db.Roles.ToDictionaryAsync(r => r.Name, r => r.Id);
        var now = DateTime.UtcNow;
        db.Users.AddRange(new User(_admin, "testadmin", "Test Admin", "unused", roles[RoleNames.Admin], now),
            new User(_pharmacist, "testpharmacist", "Test Pharmacist", "unused", roles[RoleNames.Pharmacist], now),
            new User(_cashier, "testcashier", "Test Cashier", "unused", roles[RoleNames.Cashier], now));
        var category = new MedicineCategory(Guid.NewGuid(), "Test category", null, now);
        db.MedicineCategories.Add(category);
        db.Medicines.Add(new Medicine(_medicine, category.Id, "Test medicine", null, "10 mg", "Tablet", "Tablet", false, 5, now));
        db.Patients.Add(new Patient(_patient, "Test Customer", null, null, null, null, now));
        await db.SaveChangesAsync();
        var inventory = new InventoryService(db, TimeProvider.System);
        var supplier = await inventory.CreateSupplierAsync(new("Test supplier", null, null), _admin, Ct);
        await inventory.ReceivePurchaseAsync(new(supplier.Id, "TEST-001", [new(_medicine, "TEST-BATCH", DateOnly.FromDateTime(now).AddYears(1), 10, 600, 1000)]), _admin, Ct);
    }

    public async Task DisposeAsync()
    {
        if (!string.IsNullOrEmpty(_adminConnection))
        {
            await ExecuteAdminAsync($"DROP DATABASE IF EXISTS \"{_name}_restore\" WITH (FORCE)");
            await ExecuteAdminAsync($"DROP DATABASE IF EXISTS \"{_name}\" WITH (FORCE)");
        }
    }

    [PostgreSqlFact]
    public async Task SessionRevocationSurvivesReactivationAndPasswordRecovery()
    {
        await using (var db = Db())
        {
            var identity = new IdentityService(db, new Argon2PasswordHasher(), TimeProvider.System);
            Assert.NotNull(await identity.ValidateSessionAsync(_pharmacist, 1, Ct));
            await identity.SetUserActiveAsync(_pharmacist, false, _admin, Ct);
        }
        await using (var db = Db())
        {
            var identity = new IdentityService(db, new Argon2PasswordHasher(), TimeProvider.System);
            Assert.Null(await identity.ValidateSessionAsync(_pharmacist, 1, Ct));
            await identity.SetUserActiveAsync(_pharmacist, true, _admin, Ct);
            Assert.Null(await identity.ValidateSessionAsync(_pharmacist, 1, Ct));
            Assert.NotNull(await identity.ValidateSessionAsync(_pharmacist, 2, Ct));
            (await db.Users.FindAsync(_pharmacist))!.ResetPassword("synthetic-recovery-hash");
            await db.SaveChangesAsync();
        }
        await using var verify = Db();
        var session = new IdentityService(verify, new Argon2PasswordHasher(), TimeProvider.System);
        Assert.Null(await session.ValidateSessionAsync(_pharmacist, 2, Ct));
        Assert.NotNull(await session.ValidateSessionAsync(_pharmacist, 3, Ct));
    }

    [PostgreSqlFact]
    public async Task CurrentStockReportReconcilesReservationsPaymentsReturnsAndSections()
    {
        var now = DateTime.UtcNow;
        Guid cosmetic;
        await using (var db = Db())
        {
            var category = await db.Medicines.Where(item => item.Id == _medicine).Select(item => item.CategoryId).SingleAsync();
            cosmetic = (await new CatalogueService(db, TimeProvider.System).CreateMedicineAsync(
                new(category, "Lotion", null, null, "Lotion", "Bottle", false, 0, null, "Cosmetic"), _admin, Ct)).Id;
            var supplier = await db.Suppliers.Select(item => item.Id).FirstAsync();
            await new InventoryService(db, TimeProvider.System).ReceivePurchaseAsync(new(supplier, "COS-STOCK",
                [new(cosmetic, "00123", DateOnly.FromDateTime(now).AddYears(1), 5, 200, 500)]), _admin, Ct);
        }
        var draft = await WithSales(service => service.CreateDraftAsync(new(null, null, [new(_medicine, 2), new(cosmetic, 1)]), _pharmacist, Ct));
        await WithSales(service => service.SubmitAsync(draft.Id, new([]), _pharmacist, false, Ct));
        await using (var db = Db())
        {
            var reports = new ReportService(db, TimeProvider.System);
            var report = await reports.GetCurrentStockReportAsync(null, false, Ct);
            Assert.Equal(2, report.ProductCount);
            Assert.Equal(7000, report.StockValueMinor);
            Assert.Equal(12500, report.RetailValueMinor);
            var medicine = Assert.Single(report.Rows, row => row.ProductId == _medicine);
            Assert.Equal(10, medicine.QuantityOnHand);
            Assert.Equal(2, medicine.ReservedQuantity);
            Assert.Equal(8, medicine.AvailableQuantity);
            var cosmetics = await reports.GetCurrentStockReportAsync("Cosmetic", false, Ct);
            Assert.Equal("00123", Assert.Single(cosmetics.Rows).BatchNumber);
            Assert.Equal(1000, cosmetics.StockValueMinor);
            await Assert.ThrowsAsync<ArgumentException>(() => reports.GetCurrentStockReportAsync("Other", false, Ct));
        }
        var receipt = await WithSales(service => service.CompleteSaleAsync(draft.Id, new(Guid.NewGuid(), [new("Cash", 2500, null)]), _cashier, Ct));
        await using (var db = Db())
        {
            var returns = new ReturnService(db, TimeProvider.System);
            var approval = await returns.ApproveAsync(new(draft.Id, "Synthetic return", [new(receipt.Sale.Items.Single(item => item.MedicineId == cosmetic).Id, 1)]), _admin, Ct);
            await returns.ExecuteAsync(approval.Id, new(Guid.NewGuid(), "Cash", null), _cashier, Ct);
        }
        await using var verify = Db();
        var stock = await new ReportService(verify, TimeProvider.System).GetCurrentStockReportAsync(null, true, Ct);
        Assert.All(stock.Rows, row => Assert.Equal(0, row.ReservedQuantity));
        Assert.Equal(5800, stock.StockValueMinor);
        var inventory = await new ReportService(verify, TimeProvider.System).GetInventoryReportAsync(Ct);
        Assert.Equal(inventory.InventoryCostMinor, stock.StockValueMinor);
        Assert.Equal(inventory.PotentialRetailMinor, stock.RetailValueMinor);
    }

    [PostgreSqlFact]
    public async Task CosmeticsUseThePharmacistQueueAndSplitMixedReceiptRevenue()
    {
        Guid cosmeticId;
        await using (var db = Db())
        {
            var categoryId = await db.Medicines.Where(item => item.Id == _medicine).Select(item => item.CategoryId).SingleAsync();
            var catalogue = new CatalogueService(db, TimeProvider.System);
            var input = new SaveMedicineRequest(categoryId, "Body lotion", null, null, "Lotion", "Bottle", false, 2,
                "COSMETIC123", "Cosmetic", "Test brand", "200 ml", null);
            var cosmetic = await catalogue.CreateMedicineAsync(input, _admin, Ct);
            cosmeticId = cosmetic.Id;
            Assert.False(cosmetic.RequiresPrescription);
            Assert.Equal("Cosmetic", cosmetic.ProductKind);
            await Assert.ThrowsAsync<ArgumentException>(() => catalogue.UpdateMedicineAsync(cosmetic.Id, input with { ProductKind = "Medicine" }, _admin, Ct));
            var supplier = await db.Suppliers.Select(item => item.Id).FirstAsync();
            await new InventoryService(db, TimeProvider.System).ReceivePurchaseAsync(new(supplier, "COS-001",
                [new(cosmeticId, "COS-BATCH", DateOnly.FromDateTime(DateTime.UtcNow).AddYears(1), 5, 800, 1500)]), _admin, Ct);
        }
        var draft = await WithSales(s => s.CreateDraftAsync(new(null, null, [new(_medicine, 1), new(cosmeticId, 2)]), _pharmacist, Ct));
        await Assert.ThrowsAsync<InvalidOperationException>(() => WithSales(s => s.CompleteSaleAsync(draft.Id,
            new(Guid.NewGuid(), [new("Cash", 4000, null)]), _cashier, Ct)));
        await WithSales(s => s.SubmitAsync(draft.Id, new([]), _pharmacist, false, Ct));
        var receipt = await WithSales(s => s.CompleteSaleAsync(draft.Id, new(Guid.NewGuid(), [new("Cash", 4000, null)]), _cashier, Ct));
        await using var verify = Db();
        var returns = new ReturnService(verify, TimeProvider.System);
        var approved = await returns.ApproveAsync(new(draft.Id, "Unopened cosmetic returned", [new(receipt.Sale.Items.Single(item => item.MedicineId == cosmeticId).Id, 1)]), _admin, Ct);
        await returns.ExecuteAsync(approved.Id, new(Guid.NewGuid(), "Cash", null), _cashier, Ct);
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(3));
        var report = await new ReportService(verify, TimeProvider.System).GetFinancialReportAsync(today, today, Ct);
        var cosmetics = Assert.Single(report.ProductKinds!, item => item.ProductKind == "Cosmetic");
        Assert.Equal(3000, cosmetics.GrossSalesMinor);
        Assert.Equal(1500, cosmetics.ReturnsMinor);
        Assert.Equal(1500, cosmetics.NetRevenueMinor);
        Assert.Equal(report.NetRevenueMinor, report.ProductKinds!.Sum(item => item.NetRevenueMinor));
    }

    [PostgreSqlFact]
    public async Task BarcodeAssignmentIsUniqueAndAudited()
    {
        await using (var db = Db())
        {
            var categoryId = await db.Medicines.Where(item => item.Id == _medicine).Select(item => item.CategoryId).SingleAsync();
            var catalogue = new CatalogueService(db, TimeProvider.System);
            var request = new SaveMedicineRequest(categoryId, "Test medicine", null, "10 mg", "Tablet", "Tablet", false, 5, "8901234567890");
            var updated = await catalogue.UpdateMedicineAsync(_medicine, request, _admin, Ct);
            Assert.Equal("8901234567890", updated.Barcode);
            await Assert.ThrowsAsync<InvalidOperationException>(() => catalogue.CreateMedicineAsync(
                request with { Name = "Different medicine" }, _admin, Ct));
        }

        await using var verify = Db();
        Assert.Single(await verify.AuditEvents.Where(item => item.Action == "medicine.barcode_changed" && item.EntityId == _medicine.ToString()).ToListAsync());
    }

    [PostgreSqlFact]
    public async Task CancellationReleasesReservationsAndEnforcesOwnership()
    {
        var first = await DraftAsync(10);
        await WithSales(s => s.SubmitAsync(first.Id, new([]), _pharmacist, false, Ct));
        var second = await DraftAsync(10);
        await Assert.ThrowsAsync<InvalidOperationException>(() => WithSales(s => s.SubmitAsync(second.Id, new([]), _pharmacist, false, Ct)));
        await using (var db = Db())
        {
            var service = new SalesService(db, TimeProvider.System);
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.CancelAsync(first.Id, "Wrong operator", _cashier, false, Ct));
        }
        await using (var db = Db()) await new SalesService(db, TimeProvider.System).CancelAsync(first.Id, "Customer left the pharmacy", _pharmacist, false, Ct);
        await WithSales(s => s.SubmitAsync(second.Id, new([]), _pharmacist, false, Ct));
        await using var verify = Db();
        Assert.Equal(10, await verify.StockMovements.SumAsync(m => m.QuantityDelta));
        Assert.Single(await verify.AuditEvents.Where(a => a.Action == "sale.cancelled").ToListAsync());
        Assert.Equal(SaleStatuses.Cancelled, (await verify.Sales.FindAsync(first.Id))!.Status);
    }

    [PostgreSqlFact]
    public async Task ConcurrentSalesCannotReserveOrChargeTheSameStockTwice()
    {
        var a = await DraftAsync(10); var b = await DraftAsync(10);
        var attempts = await Task.WhenAll(TryAsync(() => WithSales(s => s.SubmitAsync(a.Id, new([]), _pharmacist, false, Ct))),
            TryAsync(() => WithSales(s => s.SubmitAsync(b.Id, new([]), _pharmacist, false, Ct))));
        Assert.Single(attempts, result => result);
        await using var db = Db();
        var sale = await db.Sales.SingleAsync(s => s.Status == SaleStatuses.Submitted);
        var request = new CompleteSaleRequest(Guid.NewGuid(), [new("Cash", 10000, null)]);
        await Task.WhenAll(TryAsync(() => WithSales(s => s.CompleteSaleAsync(sale.Id, request, _cashier, Ct))),
            TryAsync(() => WithSales(s => s.CompleteSaleAsync(sale.Id, request, _cashier, Ct))));
        // A retry after a conflicting transaction must return the original receipt.
        var receipt = await WithSales(s => s.CompleteSaleAsync(sale.Id, request, _cashier, Ct));
        Assert.NotEmpty(receipt.ReceiptNumber);
        Assert.Single(await db.Payments.ToListAsync());
        Assert.Equal(0, await db.StockMovements.SumAsync(m => m.QuantityDelta));
    }

    [PostgreSqlFact]
    public async Task RepaymentsReconcileAndBackupRestoresToACleanDatabase()
    {
        var sale = await DraftAsync(10);
        await WithSales(s => s.SubmitAsync(sale.Id, new([]), _pharmacist, false, Ct));
        var receipt = await WithSales(s => s.CompleteSaleAsync(sale.Id,
            new(Guid.NewGuid(), [new("CustomerCredit", 10000, "Approved credit")]), _cashier, Ct));
        var first = new RepaymentRequest(Guid.NewGuid(), 4000, "Cash", null);
        var paid = await Repay(sale.Id, first);
        Assert.Equal(paid.Id, (await Repay(sale.Id, first)).Id);
        await Assert.ThrowsAsync<InvalidOperationException>(() => Repay(sale.Id, first with { AmountMinor = 3000 }));
        var attempts = await Task.WhenAll(TryAsync(() => Repay(sale.Id, new(Guid.NewGuid(), 4000, "Cash", null))),
            TryAsync(() => Repay(sale.Id, new(Guid.NewGuid(), 4000, "Cash", null))));
        Assert.Single(attempts, result => result);
        await using (var db = Db())
        {
            var returns = new ReturnService(db, TimeProvider.System);
            var approved = await returns.ApproveAsync(new(sale.Id, "Customer return", [new(receipt.Sale.Items.Single().Id, 2)]), _admin, Ct);
            await returns.ExecuteAsync(approved.Id, new(Guid.NewGuid(), "CustomerCredit", "Credit reduced"), _cashier, Ct);
        }
        await using (var db = Db())
        {
            var account = Assert.Single(await new CreditService(db, TimeProvider.System).ListAsync(Ct));
            Assert.Equal(0, account.OutstandingMinor);
            Assert.Equal(8000, account.RepaidMinor);
            var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(3));
            var report = await new ReportService(db, TimeProvider.System).GetFinancialReportAsync(today, today, Ct);
            Assert.Equal(8000, report.NetRevenueMinor);
            Assert.Equal(8000, report.CashCollectedMinor);
            Assert.Equal(0, report.OutstandingCreditMinor);
            Assert.Equal(2, await db.StockMovements.SumAsync(m => m.QuantityDelta));
        }
        await Assert.ThrowsAsync<InvalidOperationException>(() => Repay(sale.Id, new(Guid.NewGuid(), 1, "Cash", null)));
        await using var source = Db();
        var folder = Path.Combine(Path.GetTempPath(), _name);
        var bin = Environment.GetEnvironmentVariable("MEDIFLOW_TEST_PG_BIN")!;
        var backups = new PostgresBackupService(source, new BackupOptions(_connection, folder, bin), TimeProvider.System);
        var backup = await backups.CreateAsync(new("Isolated restore drill"), _admin, Ct);
        Assert.True((await backups.VerifyAsync(backup.Id, new("Test integrity verification"), _admin, Ct)).IntegrityVerified);
        await ExecuteAdminAsync($"CREATE DATABASE \"{_name}_restore\"");
        var target = new NpgsqlConnectionStringBuilder(_connection) { Database = _name + "_restore" };
        var info = new ProcessStartInfo(Path.Combine(bin, "pg_restore.exe")) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true };
        foreach (var arg in new[] { "--exit-on-error", "--no-owner", "--no-privileges", "--host", target.Host!, "--port", target.Port.ToString(System.Globalization.CultureInfo.InvariantCulture), "--username", target.Username!, "--dbname", target.Database!, Path.Combine(folder, backup.FileName) }) info.ArgumentList.Add(arg);
        using var process = Process.Start(info)!;
        var error = await process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        Assert.True(process.ExitCode == 0, error);
        await using var restored = new MediFlowDbContext(new DbContextOptionsBuilder<MediFlowDbContext>().UseNpgsql(target.ConnectionString).Options);
        Assert.Equal(await source.CreditRepayments.CountAsync(), await restored.CreditRepayments.CountAsync());
        Assert.Equal(await source.StockMovements.SumAsync(m => m.QuantityDelta), await restored.StockMovements.SumAsync(m => m.QuantityDelta));
        Assert.Equal(await source.Sales.CountAsync(), await restored.Sales.CountAsync());
        Assert.Empty(await restored.Database.GetPendingMigrationsAsync());
    }

    [PostgreSqlFact]
    public async Task LaterRepaymentsIncreaseCollectionsWithoutRepeatingSalesRevenue()
    {
        var sale = await DraftAsync(10);
        await WithSales(s => s.SubmitAsync(sale.Id, new([]), _pharmacist, false, Ct));
        await using (var db = Db())
        {
            var service = new SalesService(db, new FixedClock(DateTimeOffset.UtcNow.AddDays(-1)));
            await service.CompleteSaleAsync(sale.Id, new(Guid.NewGuid(), [new("CustomerCredit", 10000, "Approved credit")]), _cashier, Ct);
        }
        await Repay(sale.Id, new(Guid.NewGuid(), 1000, "Cash", null));
        await using var verify = Db();
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(3));
        var report = await new ReportService(verify, TimeProvider.System).GetFinancialReportAsync(today, today, Ct);
        Assert.Equal(0, report.NetRevenueMinor);
        Assert.Equal(1000, report.CashCollectedMinor);
        Assert.Equal(9000, report.OutstandingCreditMinor);
    }

    [PostgreSqlFact]
    public async Task CancellationAndPaymentCannotBothComplete()
    {
        var sale = await DraftAsync(10);
        await WithSales(s => s.SubmitAsync(sale.Id, new([]), _pharmacist, false, Ct));
        async Task<bool> Cancel()
        {
            await using var db = Db();
            await new SalesService(db, TimeProvider.System).CancelAsync(sale.Id, "Customer cancelled order", _pharmacist, false, Ct);
            return true;
        }
        await Task.WhenAll(TryAsync(Cancel), TryAsync(() => WithSales(s => s.CompleteSaleAsync(sale.Id, new(Guid.NewGuid(), [new("Cash", 10000, null)]), _cashier, Ct))));
        await using var verify = Db();
        var status = (await verify.Sales.FindAsync(sale.Id))!.Status;
        Assert.Contains(status, new[] { SaleStatuses.Cancelled, SaleStatuses.Completed });
        Assert.Equal(status == SaleStatuses.Completed ? 1 : 0, await verify.Payments.CountAsync());
        Assert.Equal(status == SaleStatuses.Completed ? 0 : 10, await verify.StockMovements.SumAsync(m => m.QuantityDelta));
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    [PostgreSqlFact]
    public async Task UnpaidCreditCannotBeRefundedAsCash()
    {
        var sale = await DraftAsync(10);
        await WithSales(s => s.SubmitAsync(sale.Id, new([]), _pharmacist, false, Ct));
        var receipt = await WithSales(s => s.CompleteSaleAsync(sale.Id,
            new(Guid.NewGuid(), [new("CustomerCredit", 10000, "Approved credit")]), _cashier, Ct));
        Guid returnId;
        await using (var db = Db())
        {
            returnId = (await new ReturnService(db, TimeProvider.System).ApproveAsync(new(sale.Id, "Customer return",
                [new(receipt.Sale.Items.Single().Id, 2)]), _admin, Ct)).Id;
        }
        await using (var db = Db())
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() => new ReturnService(db, TimeProvider.System)
                .ExecuteAsync(returnId, new(Guid.NewGuid(), "Cash", null), _cashier, Ct));
        }
        await using var verify = Db();
        Assert.Empty(await verify.Refunds.ToListAsync());
        Assert.Equal(0, await verify.StockMovements.SumAsync(m => m.QuantityDelta));
        await new ReturnService(verify, TimeProvider.System).ExecuteAsync(returnId, new(Guid.NewGuid(), "CustomerCredit", "Debt reduced"), _cashier, Ct);
        Assert.Equal(8000, Assert.Single(await new CreditService(verify, TimeProvider.System).ListAsync(Ct)).OutstandingMinor);
    }

    [PostgreSqlFact]
    public async Task UpgradePreservesExistingUnpaidSale()
    {
        await using var db = Db();
        var migrator = db.GetService<IMigrator>();
        var previous = db.Database.GetMigrations().ToArray()[^2];
        // This downgrade/upgrade takes place only in this test's newly created database.
        await migrator.MigrateAsync(previous);
        var id = Guid.NewGuid();
        var now = DateTime.UtcNow;
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO sales (\"Id\", \"PharmacistUserId\", \"Status\", \"TotalMinor\", \"Currency\", \"CreatedAtUtc\") VALUES ({id}, {_pharmacist}, 'Draft', 0, 'ETB', {now})");
        await migrator.MigrateAsync();
        var sale = await db.Sales.SingleAsync(s => s.Id == id);
        Assert.Equal(SaleStatuses.Draft, sale.Status);
        Assert.Null(sale.CancellationReason);
        Assert.Equal(_pharmacist, sale.PharmacistUserId);
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
    }

    private MediFlowDbContext Db() => new(new DbContextOptionsBuilder<MediFlowDbContext>().UseNpgsql(_connection).Options);
    private async Task<SaleSummary> DraftAsync(decimal quantity) => await WithSales(s => s.CreateDraftAsync(new(_patient, null, [new(_medicine, quantity)]), _pharmacist, Ct));
    private async Task<T> WithSales<T>(Func<SalesService, Task<T>> action)
    { await using var db = Db(); return await action(new SalesService(db, TimeProvider.System)); }
    private async Task<RepaymentSummary> Repay(Guid id, RepaymentRequest request)
    { await using var db = Db(); return await new CreditService(db, TimeProvider.System).ReceiveAsync(id, request, _cashier, Ct); }
    private static async Task<bool> TryAsync<T>(Func<Task<T>> action)
    {
        try { await action(); return true; }
        catch (InvalidOperationException) { return false; }
        catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.SerializationFailure) { return false; }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.SerializationFailure }) { return false; }
    }
    private async Task ExecuteAdminAsync(string sql)
    { await using var connection = new NpgsqlConnection(_adminConnection); await connection.OpenAsync(); await using var command = new NpgsqlCommand(sql, connection); await command.ExecuteNonQueryAsync(); }
}
