using System.Diagnostics;
using System.Text.Json;
using MediFlow.Application.Catalogue;
using MediFlow.Application.Clinical;
using MediFlow.Application.Inventory;
using MediFlow.Application.Sales;
using MediFlow.Domain.Identity;
using MediFlow.Domain.Sales;
using MediFlow.Infrastructure;
using MediFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

var allowExistingTestData = args.Length == 4 && args[3] == "--allow-existing-test-data";
if (args.Length is < 3 or > 4 || args[0] != "--config" || args[2] is not ("--check" or "--seed") ||
    (args.Length == 4 && (!allowExistingTestData || args[2] != "--seed")))
{
    Console.Error.WriteLine("Usage: MediFlow.DemoSeeder --config <appsettings.Local.json> --check|--seed [--allow-existing-test-data]");
    return 2;
}

try
{
    using var document = JsonDocument.Parse(await File.ReadAllTextAsync(args[1]));
    var root = document.RootElement;
    var database = root.GetProperty("Database");
    var connection = new NpgsqlConnectionStringBuilder
    {
        Host = database.GetProperty("Host").GetString(),
        Port = database.GetProperty("Port").GetInt32(),
        Database = database.GetProperty("Name").GetString(),
        Username = database.GetProperty("Username").GetString(),
        Password = database.GetProperty("Password").GetString(),
        Pooling = true,
    };

    var services = new ServiceCollection();
    services.AddLogging();
    services.AddMediFlowInfrastructure(connection.ConnectionString, Path.GetTempPath(), null);
    await using var provider = services.BuildServiceProvider();
    await using var scope = provider.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<MediFlowDbContext>();
    if (!await db.Database.CanConnectAsync()) throw new InvalidOperationException("The configured database is unavailable.");
    if ((await db.Database.GetPendingMigrationsAsync()).Any()) throw new InvalidOperationException("Apply database migrations before seeding demo data.");

    var counts = new
    {
        Categories = await db.MedicineCategories.CountAsync(),
        Medicines = await db.Medicines.CountAsync(),
        Suppliers = await db.Suppliers.CountAsync(),
        Purchases = await db.Purchases.CountAsync(),
        Batches = await db.MedicineBatches.CountAsync(),
        Patients = await db.Patients.CountAsync(),
        Prescriptions = await db.Prescriptions.CountAsync(),
        Sales = await db.Sales.CountAsync(),
    };
    Console.WriteLine($"Database: {connection.Host}:{connection.Port}/{connection.Database}");
    Console.WriteLine($"Existing records: {JsonSerializer.Serialize(counts)}");
    var hasExistingRecords = counts.Categories + counts.Medicines + counts.Suppliers + counts.Purchases +
        counts.Batches + counts.Patients + counts.Prescriptions + counts.Sales != 0;
    var demoAlreadyPresent = await db.MedicineCategories.AnyAsync(item => EF.Functions.ILike(item.Name, "DEMO - %")) ||
        await db.Medicines.AnyAsync(item => EF.Functions.ILike(item.Name, "DEMO - %")) ||
        await db.Suppliers.AnyAsync(item => EF.Functions.ILike(item.Name, "DEMO - %")) ||
        await db.Patients.AnyAsync(item => EF.Functions.ILike(item.FullName!, "DEMO Patient %")) ||
        await db.Purchases.AnyAsync(item => EF.Functions.ILike(item.InvoiceNumber!, "DEMO-INV-%")) ||
        await db.Prescriptions.AnyAsync(item => EF.Functions.ILike(item.PrescriptionNumber!, "DEMO-RX-%"));
    if (demoAlreadyPresent)
        throw new InvalidOperationException("Demo records already exist. No records were added; do not run the seeder twice.");

    var actor = await db.Users.Include(user => user.Role)
        .Where(user => user.Role.Name == RoleNames.Admin && user.IsActive)
        .OrderBy(user => user.Username).FirstOrDefaultAsync()
        ?? throw new InvalidOperationException("An active administrator account is required.");
    Console.WriteLine($"Demo actions will be attributed to administrator '{actor.Username}'.");
    if (args[2] == "--check")
    {
        Console.WriteLine(hasExistingRecords
            ? "Existing records will remain untouched. If they are all test data, seed with --allow-existing-test-data. No records were changed."
            : "Ready to seed. No records were changed.");
        return 0;
    }
    if (hasExistingRecords && !allowExistingTestData)
        throw new InvalidOperationException("The database contains records. If they are all test data, rerun with --allow-existing-test-data. No records were added.");

    var backup = root.GetProperty("Backup");
    var pgBin = backup.GetProperty("PostgreSqlBinPath").GetString()
        ?? throw new InvalidOperationException("PostgreSQL backup tool path is missing.");
    var backupFolder = Path.Combine(backup.GetProperty("DirectoryPath").GetString()!, "DemoSeedBackups");
    Directory.CreateDirectory(backupFolder);
    var backupPath = Path.Combine(backupFolder, $"mediflow-before-demo-{DateTime.UtcNow:yyyyMMdd-HHmmss}.dump");
    await RunPostgresTool(Path.Combine(pgBin, "pg_dump.exe"),
        ["--format=custom", "--no-owner", "--no-privileges", $"--file={backupPath}",
         $"--host={connection.Host}", $"--port={connection.Port}", $"--username={connection.Username}", connection.Database!],
        connection.Password!);
    if (!File.Exists(backupPath) || new FileInfo(backupPath).Length == 0)
        throw new InvalidOperationException("The safety backup could not be verified. No demo records were added.");
    await RunPostgresTool(Path.Combine(pgBin, "pg_restore.exe"), ["--list", backupPath], connection.Password!);
    Console.WriteLine($"Safety backup verified: {backupPath}");

    try
    {
        await DemoData.SeedAsync(scope.ServiceProvider, actor.Id);
    }
    catch
    {
        Console.Error.WriteLine("Demo seeding was interrupted. Some sample records may have been added; do not rerun it automatically. Keep the safety backup and inspect the database first.");
        throw;
    }
    Console.WriteLine("Demo data added successfully. Refresh the MediFlow browser page.");
    return 0;
}
catch (Exception error)
{
    Console.Error.WriteLine($"Demo seeding stopped: {error.Message}");
    return 1;
}

static async Task RunPostgresTool(string toolPath, IEnumerable<string> arguments, string password)
{
    if (!File.Exists(toolPath)) throw new InvalidOperationException($"PostgreSQL tool was not found: {toolPath}");
    var start = new ProcessStartInfo(toolPath)
    {
        UseShellExecute = false,
        RedirectStandardError = true,
        RedirectStandardOutput = true,
        CreateNoWindow = true,
    };
    foreach (var argument in arguments) start.ArgumentList.Add(argument);
    start.Environment["PGPASSWORD"] = password;
    using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not start a PostgreSQL backup tool.");
    var standardError = process.StandardError.ReadToEndAsync();
    var standardOutput = process.StandardOutput.ReadToEndAsync();
    await process.WaitForExitAsync();
    await Task.WhenAll(standardError, standardOutput);
    if (process.ExitCode != 0) throw new InvalidOperationException($"PostgreSQL backup tool failed: {standardError.Result.Trim()}");
}

static class DemoData
{
    public static async Task SeedAsync(IServiceProvider provider, Guid actor)
    {
        var catalogue = provider.GetRequiredService<ICatalogueService>();
        var inventory = provider.GetRequiredService<IInventoryService>();
        var clinical = provider.GetRequiredService<IClinicalService>();
        var sales = provider.GetRequiredService<ISalesService>();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var token = CancellationToken.None;

        var categories = new[]
        {
            await catalogue.CreateCategoryAsync(new("DEMO - Pain relief", "Sample catalogue data; not for dispensing."), actor, token),
            await catalogue.CreateCategoryAsync(new("DEMO - Digestive and supplements", "Sample catalogue data; not for dispensing."), actor, token),
            await catalogue.CreateCategoryAsync(new("DEMO - Allergy and respiratory", "Sample catalogue data; not for dispensing."), actor, token),
            await catalogue.CreateCategoryAsync(new("DEMO - Prescription medicines", "Sample catalogue data; not for dispensing."), actor, token),
        };
        var definitions = new (int Category, string Name, string Generic, string Strength, string Form, string Unit, bool Rx, int Reorder)[]
        {
            (0, "DEMO - Paracetamol", "Paracetamol", "500 mg", "Tablet", "tablet", false, 20),
            (0, "DEMO - Ibuprofen", "Ibuprofen", "200 mg", "Tablet", "tablet", false, 15),
            (1, "DEMO - Oral rehydration salts", "ORS", "20.5 g", "Sachet", "sachet", false, 12),
            (1, "DEMO - Vitamin C", "Ascorbic acid", "500 mg", "Tablet", "tablet", false, 15),
            (2, "DEMO - Cetirizine", "Cetirizine", "10 mg", "Tablet", "tablet", false, 15),
            (1, "DEMO - Omeprazole", "Omeprazole", "20 mg", "Capsule", "capsule", false, 15),
            (3, "DEMO - Amoxicillin", "Amoxicillin", "500 mg", "Capsule", "capsule", true, 20),
            (3, "DEMO - Metformin", "Metformin", "500 mg", "Tablet", "tablet", true, 30),
            (3, "DEMO - Amlodipine", "Amlodipine", "5 mg", "Tablet", "tablet", true, 20),
            (2, "DEMO - Salbutamol inhaler", "Salbutamol", "100 mcg/dose", "Inhaler", "inhaler", true, 5),
        };
        var medicines = new List<MedicineSummary>();
        foreach (var item in definitions)
            medicines.Add(await catalogue.CreateMedicineAsync(new(categories[item.Category].Id, item.Name, item.Generic,
                item.Strength, item.Form, item.Unit, item.Rx, item.Reorder), actor, token));

        var suppliers = new[]
        {
            await inventory.CreateSupplierAsync(new("DEMO - Addis Medical Wholesale", null, "Sample supplier; no real orders"), actor, token),
            await inventory.CreateSupplierAsync(new("DEMO - Blue Nile Pharma", null, "Sample supplier; no real orders"), actor, token),
            await inventory.CreateSupplierAsync(new("DEMO - East Africa Health Supply", null, "Sample supplier; no real orders"), actor, token),
        };
        ReceivePurchaseItemRequest Line(int medicine, int expiryDays, int quantity, long cost, long price) =>
            new(medicines[medicine].Id, $"DEMO-{medicine + 1:00}-{today:yyyyMM}", today.AddDays(expiryDays), quantity, cost, price);
        await inventory.ReceivePurchaseAsync(new(suppliers[0].Id, "DEMO-INV-001",
            [Line(0, 20, 120, 250, 500), Line(1, 60, 90, 400, 800), Line(6, 25, 100, 700, 1200), Line(7, 90, 120, 350, 650)]), actor, token);
        await inventory.ReceivePurchaseAsync(new(suppliers[1].Id, "DEMO-INV-002",
            [Line(2, 120, 80, 800, 1500), Line(3, 365, 100, 350, 700), Line(8, 200, 90, 500, 950)]), actor, token);
        await inventory.ReceivePurchaseAsync(new(suppliers[2].Id, "DEMO-INV-003",
            [Line(4, 45, 90, 300, 600), Line(5, 300, 90, 650, 1100), Line(9, 400, 30, 11000, 18000)]), actor, token);

        var patients = new[]
        {
            await clinical.CreatePatientAsync(new("DEMO Patient 01", null, "Female", null, 34), actor, token),
            await clinical.CreatePatientAsync(new("DEMO Patient 02", null, "Male", null, 57), actor, token),
            await clinical.CreatePatientAsync(new("DEMO Patient 03", null, "Female", null, 42), actor, token),
            await clinical.CreatePatientAsync(new("DEMO Patient 04", null, "Male", null, 28), actor, token),
        };
        var prescriptions = new[]
        {
            await clinical.CreatePrescriptionAsync(new(patients[0].Id, "DEMO-RX-001", today, "DEMO Prescriber", "DEMO Clinic", "Synthetic training record",
                [new(medicines[6].Id, "500 mg", "Three times daily", "5 days", "Training data only")]), actor, token),
            await clinical.CreatePrescriptionAsync(new(patients[1].Id, "DEMO-RX-002", today, "DEMO Prescriber", "DEMO Clinic", "Synthetic training record",
                [new(medicines[7].Id, "500 mg", "Twice daily", "30 days", "Training data only")]), actor, token),
            await clinical.CreatePrescriptionAsync(new(patients[2].Id, "DEMO-RX-003", today, "DEMO Prescriber", "DEMO Clinic", "Synthetic training record",
                [new(medicines[8].Id, "5 mg", "Once daily", "30 days", "Training data only")]), actor, token),
        };

        await PaidSale(null, null, [(0, 2), (2, 1)], PaymentMethods.Cash, null);
        await PaidSale(patients[0].Id, prescriptions[0].Prescription.Id, [(6, 10)], PaymentMethods.Cash, null);
        await PaidSale(null, null, [(4, 1), (3, 2)], PaymentMethods.MobilePayment, "DEMO-PAY-003");
        await PaidSale(patients[1].Id, prescriptions[1].Prescription.Id, [(7, 30)], PaymentMethods.BankTransfer, "DEMO-PAY-004");
        var queued = await sales.CreateDraftAsync(new(patients[2].Id, prescriptions[2].Prescription.Id,
            [new(medicines[8].Id, 15)]), actor, token);
        await sales.SubmitAsync(queued.Id, new([]), actor, true, token);
        await sales.CreateDraftAsync(new(null, null, [new(medicines[5].Id, 2)]), actor, token);
        Console.WriteLine("Added 4 categories, 10 medicines, 3 suppliers, 3 purchases, 10 batches, 4 synthetic patients, 3 prescriptions, 4 paid sales, 1 cashier queue sale, and 1 draft.");
        return;

        async Task PaidSale(Guid? patientId, Guid? prescriptionId, (int Medicine, int Quantity)[] lines, string method, string? reference)
        {
            var draft = await sales.CreateDraftAsync(new(patientId, prescriptionId,
                lines.Select(line => new DraftSaleItemRequest(medicines[line.Medicine].Id, line.Quantity)).ToArray()), actor, token);
            var submitted = await sales.SubmitAsync(draft.Id, new([]), actor, true, token);
            await sales.CompleteSaleAsync(submitted.Id,
                new(Guid.NewGuid(), [new(method, submitted.TotalMinor, reference)]), actor, token);
        }
    }
}
