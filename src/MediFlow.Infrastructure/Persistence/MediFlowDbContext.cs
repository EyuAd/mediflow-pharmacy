using MediFlow.Domain.Auditing;
using MediFlow.Domain.Catalogue;
using MediFlow.Domain.Clinical;
using MediFlow.Domain.Identity;
using MediFlow.Domain.Inventory;
using MediFlow.Domain.Returns;
using MediFlow.Domain.Sales;
using Microsoft.EntityFrameworkCore;

namespace MediFlow.Infrastructure.Persistence;

public sealed class MediFlowDbContext(DbContextOptions<MediFlowDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    public DbSet<Role> Roles => Set<Role>();

    public DbSet<PermissionGrant> Permissions => Set<PermissionGrant>();

    public DbSet<RolePermissionGrant> RolePermissions => Set<RolePermissionGrant>();

    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();

    public DbSet<MedicineCategory> MedicineCategories => Set<MedicineCategory>();

    public DbSet<Medicine> Medicines => Set<Medicine>();

    public DbSet<Supplier> Suppliers => Set<Supplier>();

    public DbSet<Purchase> Purchases => Set<Purchase>();

    public DbSet<PurchaseItem> PurchaseItems => Set<PurchaseItem>();

    public DbSet<MedicineBatch> MedicineBatches => Set<MedicineBatch>();

    public DbSet<StockMovement> StockMovements => Set<StockMovement>();

    public DbSet<StockAdjustment> StockAdjustments => Set<StockAdjustment>();

    public DbSet<Patient> Patients => Set<Patient>();

    public DbSet<Prescription> Prescriptions => Set<Prescription>();

    public DbSet<PrescriptionItem> PrescriptionItems => Set<PrescriptionItem>();

    public DbSet<Sale> Sales => Set<Sale>();

    public DbSet<SaleItem> SaleItems => Set<SaleItem>();

    public DbSet<SaleItemAllocation> SaleItemAllocations => Set<SaleItemAllocation>();

    public DbSet<PrescriptionOverride> PrescriptionOverrides => Set<PrescriptionOverride>();

    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<CreditRepayment> CreditRepayments => Set<CreditRepayment>();

    public DbSet<SaleReturn> SaleReturns => Set<SaleReturn>();
    public DbSet<ReturnItem> ReturnItems => Set<ReturnItem>();
    public DbSet<ReturnAllocation> ReturnAllocations => Set<ReturnAllocation>();
    public DbSet<Refund> Refunds => Set<Refund>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ConfigureUsers(modelBuilder);
        ConfigureRoles(modelBuilder);
        ConfigurePermissions(modelBuilder);
        ConfigureAudit(modelBuilder);
        ConfigureCatalogue(modelBuilder);
        ConfigureInventory(modelBuilder);
        ConfigureClinical(modelBuilder);
        ConfigureSales(modelBuilder);
        ConfigureReturns(modelBuilder);
        SeedAuthorization(modelBuilder);
    }

    private static void ConfigureReturns(ModelBuilder modelBuilder)
    {
        var returns = modelBuilder.Entity<SaleReturn>();
        returns.ToTable("sale_returns"); returns.HasKey(item => item.Id);
        returns.Property(item => item.Status).HasMaxLength(24).IsRequired(); returns.Property(item => item.Reason).HasMaxLength(1000).IsRequired();
        returns.Property(item => item.Currency).HasMaxLength(3).IsFixedLength().IsRequired();
        returns.HasOne<Sale>().WithMany().HasForeignKey(item => item.SaleId).OnDelete(DeleteBehavior.Restrict);
        returns.HasOne<User>().WithMany().HasForeignKey(item => item.ApprovedByUserId).OnDelete(DeleteBehavior.Restrict);
        returns.HasOne<User>().WithMany().HasForeignKey(item => item.ExecutedByUserId).OnDelete(DeleteBehavior.Restrict);
        returns.HasIndex(item => new { item.Status, item.ApprovedAtUtc }); returns.HasIndex(item => item.CompletionKey).IsUnique();

        var items = modelBuilder.Entity<ReturnItem>();
        items.ToTable("return_items"); items.HasKey(item => item.Id); items.Property(item => item.Quantity).HasPrecision(18, 3);
        items.HasOne<SaleReturn>().WithMany().HasForeignKey(item => item.ReturnId).OnDelete(DeleteBehavior.Restrict);
        items.HasOne<SaleItem>().WithMany().HasForeignKey(item => item.SaleItemId).OnDelete(DeleteBehavior.Restrict);
        items.HasIndex(item => item.SaleItemId);

        var allocations = modelBuilder.Entity<ReturnAllocation>();
        allocations.ToTable("return_allocations"); allocations.HasKey(item => item.Id); allocations.Property(item => item.Quantity).HasPrecision(18, 3);
        allocations.HasOne<ReturnItem>().WithMany().HasForeignKey(item => item.ReturnItemId).OnDelete(DeleteBehavior.Restrict);
        allocations.HasOne<MedicineBatch>().WithMany().HasForeignKey(item => item.BatchId).OnDelete(DeleteBehavior.Restrict);
        allocations.HasIndex(item => item.BatchId);

        var refunds = modelBuilder.Entity<Refund>();
        refunds.ToTable("refunds"); refunds.HasKey(item => item.Id); refunds.Property(item => item.Method).HasMaxLength(40).IsRequired();
        refunds.Property(item => item.Currency).HasMaxLength(3).IsFixedLength().IsRequired(); refunds.Property(item => item.Reference).HasMaxLength(120);
        refunds.HasOne<SaleReturn>().WithMany().HasForeignKey(item => item.ReturnId).OnDelete(DeleteBehavior.Restrict);
        refunds.HasOne<User>().WithMany().HasForeignKey(item => item.ExecutedByUserId).OnDelete(DeleteBehavior.Restrict);
        refunds.HasIndex(item => item.ReturnId).IsUnique();
    }

    private static void ConfigureSales(ModelBuilder modelBuilder)
    {
        var sales = modelBuilder.Entity<Sale>();
        sales.ToTable("sales");
        sales.HasKey(item => item.Id);
        sales.Property(item => item.Status).HasMaxLength(24).IsRequired();
        sales.Property(item => item.Currency).HasMaxLength(3).IsFixedLength().IsRequired();
        sales.Property(item => item.ReceiptNumber).HasMaxLength(40);
        sales.Property(item => item.CancellationReason).HasMaxLength(500);
        sales.HasOne<User>().WithMany().HasForeignKey(item => item.CancelledByUserId).OnDelete(DeleteBehavior.Restrict);
        sales.HasOne<User>().WithMany().HasForeignKey(item => item.PharmacistUserId).OnDelete(DeleteBehavior.Restrict);
        sales.HasOne<Patient>().WithMany().HasForeignKey(item => item.PatientId).OnDelete(DeleteBehavior.Restrict);
        sales.HasOne<Prescription>().WithMany().HasForeignKey(item => item.PrescriptionId).OnDelete(DeleteBehavior.Restrict);
        sales.HasIndex(item => new { item.Status, item.CreatedAtUtc });
        sales.HasIndex(item => item.ReceiptNumber).IsUnique();
        sales.HasIndex(item => item.CompletionKey).IsUnique();
        sales.HasOne<User>().WithMany().HasForeignKey(item => item.CashierUserId).OnDelete(DeleteBehavior.Restrict);

        var items = modelBuilder.Entity<SaleItem>();
        items.ToTable("sale_items");
        items.HasKey(item => item.Id);
        items.Property(item => item.MedicineNameSnapshot).HasMaxLength(160).IsRequired();
        items.Property(item => item.Quantity).HasPrecision(18, 3);
        items.HasOne<Sale>().WithMany().HasForeignKey(item => item.SaleId).OnDelete(DeleteBehavior.Restrict);
        items.HasOne<Medicine>().WithMany().HasForeignKey(item => item.MedicineId).OnDelete(DeleteBehavior.Restrict);
        items.HasIndex(item => new { item.SaleId, item.MedicineId }).IsUnique();

        var allocations = modelBuilder.Entity<SaleItemAllocation>();
        allocations.ToTable("sale_item_allocations");
        allocations.HasKey(item => item.Id);
        allocations.Property(item => item.Quantity).HasPrecision(18, 3);
        allocations.HasOne<SaleItem>().WithMany().HasForeignKey(item => item.SaleItemId).OnDelete(DeleteBehavior.Restrict);
        allocations.HasOne<MedicineBatch>().WithMany().HasForeignKey(item => item.BatchId).OnDelete(DeleteBehavior.Restrict);
        allocations.HasIndex(item => item.BatchId);

        var overrides = modelBuilder.Entity<PrescriptionOverride>();
        overrides.ToTable("prescription_overrides");
        overrides.HasKey(item => item.Id);
        overrides.Property(item => item.Reason).HasMaxLength(1000).IsRequired();
        overrides.HasOne<Sale>().WithMany().HasForeignKey(item => item.SaleId).OnDelete(DeleteBehavior.Restrict);
        overrides.HasOne<Medicine>().WithMany().HasForeignKey(item => item.MedicineId).OnDelete(DeleteBehavior.Restrict);
        overrides.HasOne<User>().WithMany().HasForeignKey(item => item.PharmacistUserId).OnDelete(DeleteBehavior.Restrict);
        overrides.HasIndex(item => item.SaleId);

        var payments = modelBuilder.Entity<Payment>();
        payments.ToTable("payments");
        payments.HasKey(item => item.Id);
        payments.Property(item => item.Method).HasMaxLength(40).IsRequired();
        payments.Property(item => item.Currency).HasMaxLength(3).IsFixedLength().IsRequired();
        payments.Property(item => item.Reference).HasMaxLength(120);
        payments.HasOne<Sale>().WithMany().HasForeignKey(item => item.SaleId).OnDelete(DeleteBehavior.Restrict);
        payments.HasOne<User>().WithMany().HasForeignKey(item => item.ReceivedByUserId).OnDelete(DeleteBehavior.Restrict);
        payments.HasIndex(item => item.SaleId);

        var repayments = modelBuilder.Entity<CreditRepayment>();
        repayments.ToTable("credit_repayments"); repayments.HasKey(item => item.Id);
        repayments.Property(item => item.Method).HasMaxLength(40).IsRequired();
        repayments.Property(item => item.Currency).HasMaxLength(3).IsFixedLength().IsRequired();
        repayments.Property(item => item.Reference).HasMaxLength(120);
        repayments.HasOne<Sale>().WithMany().HasForeignKey(item => item.SaleId).OnDelete(DeleteBehavior.Restrict);
        repayments.HasOne<User>().WithMany().HasForeignKey(item => item.ReceivedByUserId).OnDelete(DeleteBehavior.Restrict);
        repayments.HasIndex(item => item.IdempotencyKey).IsUnique();
        repayments.HasIndex(item => item.ReceivedAtUtc);

        modelBuilder.HasSequence<long>("receipt_number_sequence").StartsAt(1).IncrementsBy(1);
    }

    private static void ConfigureClinical(ModelBuilder modelBuilder)
    {
        var patients = modelBuilder.Entity<Patient>();
        patients.ToTable("patients");
        patients.HasKey(item => item.Id);
        patients.Property(item => item.FullName).HasMaxLength(160);
        patients.Property(item => item.Phone).HasMaxLength(40);
        patients.Property(item => item.Sex).HasMaxLength(20);
        patients.HasIndex(item => item.FullName);
        patients.HasIndex(item => item.Phone);

        var prescriptions = modelBuilder.Entity<Prescription>();
        prescriptions.ToTable("prescriptions");
        prescriptions.HasKey(item => item.Id);
        prescriptions.Property(item => item.PrescriptionNumber).HasMaxLength(100);
        prescriptions.Property(item => item.PrescriberName).HasMaxLength(160);
        prescriptions.Property(item => item.Institution).HasMaxLength(200);
        prescriptions.Property(item => item.Notes).HasMaxLength(2000);
        prescriptions.HasOne(item => item.Patient).WithMany().HasForeignKey(item => item.PatientId).OnDelete(DeleteBehavior.Restrict);
        prescriptions.HasIndex(item => item.CreatedAtUtc);
        prescriptions.HasIndex(item => item.PrescriptionNumber);

        var prescriptionItems = modelBuilder.Entity<PrescriptionItem>();
        prescriptionItems.ToTable("prescription_items");
        prescriptionItems.HasKey(item => item.Id);
        prescriptionItems.Property(item => item.MedicineNameSnapshot).HasMaxLength(160).IsRequired();
        prescriptionItems.Property(item => item.Dosage).HasMaxLength(200);
        prescriptionItems.Property(item => item.Frequency).HasMaxLength(200);
        prescriptionItems.Property(item => item.Duration).HasMaxLength(200);
        prescriptionItems.Property(item => item.Instructions).HasMaxLength(1000);
        prescriptionItems.HasOne(item => item.Prescription).WithMany().HasForeignKey(item => item.PrescriptionId).OnDelete(DeleteBehavior.Restrict);
        prescriptionItems.HasOne(item => item.Medicine).WithMany().HasForeignKey(item => item.MedicineId).OnDelete(DeleteBehavior.Restrict);
        prescriptionItems.HasIndex(item => item.PrescriptionId);
    }

    private static void ConfigureInventory(ModelBuilder modelBuilder)
    {
        var suppliers = modelBuilder.Entity<Supplier>();
        suppliers.ToTable("suppliers");
        suppliers.HasKey(item => item.Id);
        suppliers.Property(item => item.Name).HasMaxLength(160).IsRequired();
        suppliers.Property(item => item.NormalizedName).HasMaxLength(160).IsRequired();
        suppliers.Property(item => item.Phone).HasMaxLength(40);
        suppliers.Property(item => item.Address).HasMaxLength(500);
        suppliers.HasIndex(item => item.NormalizedName).IsUnique();

        var purchases = modelBuilder.Entity<Purchase>();
        purchases.ToTable("purchases");
        purchases.HasKey(item => item.Id);
        purchases.Property(item => item.InvoiceNumber).HasMaxLength(100);
        purchases.Property(item => item.Currency).HasMaxLength(3).IsFixedLength().IsRequired();
        purchases.HasOne(item => item.Supplier).WithMany().HasForeignKey(item => item.SupplierId).OnDelete(DeleteBehavior.Restrict);
        purchases.HasIndex(item => item.ReceivedAtUtc);

        var batches = modelBuilder.Entity<MedicineBatch>();
        batches.ToTable("medicine_batches");
        batches.HasKey(item => item.Id);
        batches.Property(item => item.BatchNumber).HasMaxLength(100).IsRequired();
        batches.Property(item => item.Currency).HasMaxLength(3).IsFixedLength().IsRequired();
        batches.HasOne(item => item.Medicine).WithMany().HasForeignKey(item => item.MedicineId).OnDelete(DeleteBehavior.Restrict);
        batches.HasIndex(item => item.ExpiryDate);
        batches.HasIndex(item => new { item.MedicineId, item.BatchNumber });

        var purchaseItems = modelBuilder.Entity<PurchaseItem>();
        purchaseItems.ToTable("purchase_items");
        purchaseItems.HasKey(item => item.Id);
        purchaseItems.Property(item => item.MedicineNameSnapshot).HasMaxLength(160).IsRequired();
        purchaseItems.Property(item => item.Quantity).HasPrecision(18, 3);
        purchaseItems.HasOne(item => item.Purchase).WithMany().HasForeignKey(item => item.PurchaseId).OnDelete(DeleteBehavior.Restrict);
        purchaseItems.HasOne(item => item.Medicine).WithMany().HasForeignKey(item => item.MedicineId).OnDelete(DeleteBehavior.Restrict);
        purchaseItems.HasOne(item => item.Batch).WithOne().HasForeignKey<PurchaseItem>(item => item.BatchId).OnDelete(DeleteBehavior.Restrict);

        var movements = modelBuilder.Entity<StockMovement>();
        movements.ToTable("stock_movements");
        movements.HasKey(item => item.Id);
        movements.Property(item => item.QuantityDelta).HasPrecision(18, 3);
        movements.Property(item => item.MovementType).HasMaxLength(40).IsRequired();
        movements.Property(item => item.ReferenceType).HasMaxLength(80).IsRequired();
        movements.HasOne(item => item.Batch).WithMany().HasForeignKey(item => item.BatchId).OnDelete(DeleteBehavior.Restrict);
        movements.HasIndex(item => new { item.BatchId, item.OccurredAtUtc });
        movements.HasIndex(item => new { item.ReferenceType, item.ReferenceId });

        var adjustments = modelBuilder.Entity<StockAdjustment>();
        adjustments.ToTable("stock_adjustments");
        adjustments.HasKey(item => item.Id);
        adjustments.Property(item => item.QuantityDelta).HasPrecision(18, 3);
        adjustments.Property(item => item.Reason).HasMaxLength(1000).IsRequired();
        adjustments.HasOne<MedicineBatch>().WithMany().HasForeignKey(item => item.BatchId).OnDelete(DeleteBehavior.Restrict);
        adjustments.HasOne<User>().WithMany().HasForeignKey(item => item.ActorUserId).OnDelete(DeleteBehavior.Restrict);
        adjustments.HasIndex(item => item.OccurredAtUtc);
    }

    private static void ConfigureCatalogue(ModelBuilder modelBuilder)
    {
        var categories = modelBuilder.Entity<MedicineCategory>();
        categories.ToTable("medicine_categories");
        categories.HasKey(item => item.Id);
        categories.Property(item => item.Name).HasMaxLength(100).IsRequired();
        categories.Property(item => item.NormalizedName).HasMaxLength(100).IsRequired();
        categories.Property(item => item.Description).HasMaxLength(500);
        categories.HasIndex(item => item.NormalizedName).IsUnique();

        var medicines = modelBuilder.Entity<Medicine>();
        medicines.ToTable("medicines");
        medicines.HasKey(item => item.Id);
        medicines.Property(item => item.Name).HasMaxLength(160).IsRequired();
        medicines.Property(item => item.GenericName).HasMaxLength(160);
        medicines.Property(item => item.Strength).HasMaxLength(80);
        medicines.Property(item => item.DosageForm).HasMaxLength(80).IsRequired();
        medicines.Property(item => item.SellingUnit).HasMaxLength(40).IsRequired();
        medicines.Property(item => item.Barcode).HasMaxLength(128);
        medicines.Property(item => item.ProductKind).HasMaxLength(16).HasDefaultValue("Medicine");
        medicines.Property(item => item.Brand).HasMaxLength(160);
        medicines.Property(item => item.Size).HasMaxLength(80);
        medicines.Property(item => item.Shade).HasMaxLength(80);
        medicines.Property(item => item.ReorderLevel).HasPrecision(18, 3);
        medicines.HasOne(item => item.Category).WithMany().HasForeignKey(item => item.CategoryId).OnDelete(DeleteBehavior.Restrict);
        medicines.HasIndex(item => item.Name);
        medicines.HasIndex(item => item.GenericName);
        medicines.HasIndex(item => item.Barcode).IsUnique();
    }

    private static void ConfigureUsers(ModelBuilder modelBuilder)
    {
        var users = modelBuilder.Entity<User>();
        users.ToTable("users");
        users.HasKey(user => user.Id);
        users.Property(user => user.Username).HasMaxLength(64).IsRequired();
        users.HasIndex(user => user.Username).IsUnique();
        users.Property(user => user.FullName).HasMaxLength(160).IsRequired();
        users.Property(user => user.PasswordHash).HasMaxLength(512).IsRequired();
        users.Property(user => user.SessionVersion).HasDefaultValue(1);
        users.HasOne(user => user.Role).WithMany().HasForeignKey(user => user.RoleId).OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureRoles(ModelBuilder modelBuilder)
    {
        var roles = modelBuilder.Entity<Role>();
        roles.ToTable("roles");
        roles.HasKey(role => role.Id);
        roles.Property(role => role.Name).HasMaxLength(64).IsRequired();
        roles.HasIndex(role => role.Name).IsUnique();
    }

    private static void ConfigurePermissions(ModelBuilder modelBuilder)
    {
        var permissions = modelBuilder.Entity<PermissionGrant>();
        permissions.ToTable("permissions");
        permissions.HasKey(permission => permission.Id);
        permissions.Property(permission => permission.Code).HasMaxLength(128).IsRequired();
        permissions.HasIndex(permission => permission.Code).IsUnique();

        var rolePermissions = modelBuilder.Entity<RolePermissionGrant>();
        rolePermissions.ToTable("role_permissions");
        rolePermissions.HasKey(item => new { item.RoleId, item.PermissionId });
        rolePermissions.HasOne(item => item.Role).WithMany(role => role.RolePermissions).HasForeignKey(item => item.RoleId);
        rolePermissions.HasOne(item => item.Permission).WithMany(permission => permission.RolePermissions).HasForeignKey(item => item.PermissionId);
    }

    private static void ConfigureAudit(ModelBuilder modelBuilder)
    {
        var audit = modelBuilder.Entity<AuditEvent>();
        audit.ToTable("audit_events");
        audit.HasKey(item => item.Id);
        audit.Property(item => item.Action).HasMaxLength(128).IsRequired();
        audit.Property(item => item.EntityType).HasMaxLength(128).IsRequired();
        audit.Property(item => item.EntityId).HasMaxLength(128).IsRequired();
        audit.Property(item => item.Reason).HasMaxLength(1000);
        audit.HasIndex(item => item.OccurredAtUtc);
    }

    private static void SeedAuthorization(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Role>().HasData(
            new Role(SeedIds.AdminRole, RoleNames.Admin),
            new Role(SeedIds.PharmacistRole, RoleNames.Pharmacist),
            new Role(SeedIds.CashierRole, RoleNames.Cashier));

        modelBuilder.Entity<PermissionGrant>().HasData(
            SeedIds.Permissions.Select(item => new PermissionGrant(item.Value, item.Key)));

        var adminPermissions = PermissionCodes.All;
        var pharmacistPermissions = new[]
        {
            PermissionCodes.StockView,
            PermissionCodes.PatientsManage,
            PermissionCodes.PrescriptionsManage,
            PermissionCodes.SalesPrepare,
            PermissionCodes.SalesSubmit,
            PermissionCodes.PrescriptionOverride,
            PermissionCodes.PaymentsReceive,
            PermissionCodes.ReturnsExecute,
        };
        var cashierPermissions = new[]
        {
            PermissionCodes.StockView,
            PermissionCodes.PaymentsReceive,
            PermissionCodes.ReturnsExecute,
        };

        var mappings = adminPermissions.Select(code => new { RoleId = SeedIds.AdminRole, PermissionId = SeedIds.Permissions[code] })
            .Concat(pharmacistPermissions.Select(code => new { RoleId = SeedIds.PharmacistRole, PermissionId = SeedIds.Permissions[code] }))
            .Concat(cashierPermissions.Select(code => new { RoleId = SeedIds.CashierRole, PermissionId = SeedIds.Permissions[code] }));

        modelBuilder.Entity<RolePermissionGrant>().HasData(mappings);
    }
}
