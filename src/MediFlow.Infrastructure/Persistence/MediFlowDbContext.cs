using MediFlow.Domain.Auditing;
using MediFlow.Domain.Catalogue;
using MediFlow.Domain.Identity;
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

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ConfigureUsers(modelBuilder);
        ConfigureRoles(modelBuilder);
        ConfigurePermissions(modelBuilder);
        ConfigureAudit(modelBuilder);
        ConfigureCatalogue(modelBuilder);
        SeedAuthorization(modelBuilder);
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
        medicines.Property(item => item.ReorderLevel).HasPrecision(18, 3);
        medicines.HasOne(item => item.Category).WithMany().HasForeignKey(item => item.CategoryId).OnDelete(DeleteBehavior.Restrict);
        medicines.HasIndex(item => item.Name);
        medicines.HasIndex(item => item.GenericName);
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
            PermissionCodes.SalesPrepare,
            PermissionCodes.SalesSubmit,
            PermissionCodes.PrescriptionOverride,
        };
        var cashierPermissions = new[]
        {
            PermissionCodes.StockView,
            PermissionCodes.PaymentsReceive,
        };

        var mappings = adminPermissions.Select(code => new { RoleId = SeedIds.AdminRole, PermissionId = SeedIds.Permissions[code] })
            .Concat(pharmacistPermissions.Select(code => new { RoleId = SeedIds.PharmacistRole, PermissionId = SeedIds.Permissions[code] }))
            .Concat(cashierPermissions.Select(code => new { RoleId = SeedIds.CashierRole, PermissionId = SeedIds.Permissions[code] }));

        modelBuilder.Entity<RolePermissionGrant>().HasData(mappings);
    }
}
