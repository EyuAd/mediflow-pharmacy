using MediFlow.Application.Auditing;
using MediFlow.Application.Backups;
using MediFlow.Application.Catalogue;
using MediFlow.Application.Clinical;
using MediFlow.Application.Identity;
using MediFlow.Application.Inventory;
using MediFlow.Application.Reports;
using MediFlow.Application.Returns;
using MediFlow.Application.Sales;
using MediFlow.Infrastructure.Auditing;
using MediFlow.Infrastructure.Backups;
using MediFlow.Infrastructure.Catalogue;
using MediFlow.Infrastructure.Clinical;
using MediFlow.Infrastructure.Identity;
using MediFlow.Infrastructure.Inventory;
using MediFlow.Infrastructure.Persistence;
using MediFlow.Infrastructure.Reports;
using MediFlow.Infrastructure.Returns;
using MediFlow.Infrastructure.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MediFlow.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddMediFlowInfrastructure(
        this IServiceCollection services,
        string connectionString,
        string backupDirectory,
        string? postgreSqlBinPath)
    {
        services.AddDbContext<MediFlowDbContext>(options => options.UseNpgsql(connectionString));
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IPasswordHasher, Argon2PasswordHasher>();
        services.AddScoped<IIdentityService, IdentityService>();
        services.AddScoped<ICatalogueService, CatalogueService>();
        services.AddScoped<IInventoryService, InventoryService>();
        services.AddScoped<IClinicalService, ClinicalService>();
        services.AddScoped<ISalesService, SalesService>();
        services.AddScoped<ICreditService, CreditService>();
        services.AddScoped<IReturnService, ReturnService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddSingleton(new BackupOptions(connectionString, backupDirectory, postgreSqlBinPath));
        services.AddScoped<IBackupService, PostgresBackupService>();
        return services;
    }
}
