namespace MediFlow.Domain.Identity;

public static class PermissionCodes
{
    public const string UsersManage = "users.manage";
    public const string CatalogueManage = "catalogue.manage";
    public const string PurchasesManage = "purchases.manage";
    public const string PatientsManage = "patients.manage";
    public const string PrescriptionsManage = "prescriptions.manage";
    public const string StockView = "stock.view";
    public const string StockAdjust = "stock.adjust";
    public const string SalesPrepare = "sales.prepare";
    public const string SalesSubmit = "sales.submit";
    public const string PrescriptionOverride = "prescriptions.override_warning";
    public const string PaymentsReceive = "payments.receive";
    public const string ReturnsApprove = "returns.approve";
    public const string ReturnsExecute = "returns.execute";
    public const string ReportsFinancialView = "reports.financial.view";
    public const string AuditView = "audit.view";
    public const string BackupCreate = "backup.create";
    public const string BackupRestore = "backup.restore";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        UsersManage,
        CatalogueManage,
        PurchasesManage,
        PatientsManage,
        PrescriptionsManage,
        StockView,
        StockAdjust,
        SalesPrepare,
        SalesSubmit,
        PrescriptionOverride,
        PaymentsReceive,
        ReturnsApprove,
        ReturnsExecute,
        ReportsFinancialView,
        AuditView,
        BackupCreate,
        BackupRestore,
    };
}
