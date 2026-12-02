using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using MediFlow.Api.Security;
using MediFlow.Domain.Identity;
using MediFlow.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MediFlow.Api.IntegrationTests;

public sealed class WorkflowPermissionTests
{
    [Theory]
    [InlineData(RoleNames.Cashier, "/api/sales/11111111-1111-1111-1111-111111111111/cancel", true)]
    [InlineData(RoleNames.Pharmacist, "/api/users", false)]
    [InlineData(RoleNames.Pharmacist, "/api/backups/schedule", false)]
    [InlineData(RoleNames.Pharmacist, "/api/audit", false)]
    [InlineData(RoleNames.Pharmacist, "/api/purchases/receive", true)]
    [InlineData(RoleNames.Pharmacist, "/api/catalogue/medicines", true)]
    [InlineData(RoleNames.Pharmacist, "/api/stock/adjustments", true)]
    [InlineData(RoleNames.Pharmacist, "/api/returns/eligible-sales", false)]
    [InlineData(RoleNames.Pharmacist, "/api/returns/approve", true)]
    [InlineData(RoleNames.Pharmacist, "/api/reports/financial?from=2026-12-01&to=2026-12-02", false)]
    [InlineData(RoleNames.Cashier, "/api/backups/schedule", false)]
    [InlineData(RoleNames.Cashier, "/api/sales/drafts", true)]
    [InlineData(RoleNames.Cashier, "/api/sales/11111111-1111-1111-1111-111111111111/submit", true)]
    [InlineData(RoleNames.Cashier, "/api/catalogue/medicines", true)]
    [InlineData(RoleNames.Cashier, "/api/reports/stock", false)]
    [InlineData(RoleNames.Cashier, "/api/returns/approve", true)]
    [InlineData(RoleNames.Pharmacist, "/api/reports/stock", false)]
    public async Task AuthenticatedRolesCannotUseForbiddenWorkflows(string role, string path, bool post)
    {
        await using var factory = new PermissionFactory(role);
        using var client = factory.CreateClient();
        using var response = post ? await client.PostAsJsonAsync(path, new { reason = "Customer changed their mind" }) : await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task AdministratorCanReadBackupSchedule()
    {
        await using var factory = new PermissionFactory(RoleNames.Admin);
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/api/backups/schedule");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public void SeededPharmacistIncludesCashierDutiesWithoutAdministrativeAccess()
    {
        using var db = new MediFlowDbContext(new DbContextOptionsBuilder<MediFlowDbContext>()
            .UseNpgsql("Host=localhost;Database=permission_model;Username=permission_model").Options);
        var pharmacist = SeededPermissions(db, RoleNames.Pharmacist);
        var cashier = SeededPermissions(db, RoleNames.Cashier);
        Assert.All(cashier, permission => Assert.Contains(permission, pharmacist));
        Assert.Contains(PermissionCodes.SalesPrepare, pharmacist);
        Assert.Contains(PermissionCodes.SalesSubmit, pharmacist);
        Assert.Contains(PermissionCodes.PatientsManage, pharmacist);
        Assert.Contains(PermissionCodes.PrescriptionsManage, pharmacist);
        Assert.Contains(PermissionCodes.PrescriptionOverride, pharmacist);
        Assert.DoesNotContain(PermissionCodes.SalesPrepare, cashier);
        Assert.DoesNotContain(PermissionCodes.SalesSubmit, cashier);
        Assert.DoesNotContain(PermissionCodes.ReturnsApprove, pharmacist);
        Assert.DoesNotContain(PermissionCodes.UsersManage, pharmacist);
        Assert.DoesNotContain(PermissionCodes.BackupCreate, pharmacist);
        Assert.DoesNotContain(PermissionCodes.ReportsFinancialView, pharmacist);
    }

    private static string[] SeededPermissions(MediFlowDbContext db, string role)
    {
        // Read the real authorization seed, without connecting to a database.
        var model = db.GetService<IDesignTimeModel>().Model;
        var roleId = (Guid)model.FindEntityType(typeof(Role))!.GetSeedData()
            .Single(item => (string)item[nameof(Role.Name)]! == role)[nameof(Role.Id)]!;
        var permissionIds = model.FindEntityType(typeof(RolePermissionGrant))!.GetSeedData()
            .Where(item => (Guid)item[nameof(RolePermissionGrant.RoleId)]! == roleId)
            .Select(item => (Guid)item[nameof(RolePermissionGrant.PermissionId)]!).ToHashSet();
        return model.FindEntityType(typeof(PermissionGrant))!.GetSeedData()
            .Where(item => permissionIds.Contains((Guid)item[nameof(PermissionGrant.Id)]!))
            .Select(item => (string)item[nameof(PermissionGrant.Code)]!).ToArray();
    }

    private sealed class PermissionFactory(string role) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder) => builder.ConfigureTestServices(services =>
        {
            services.AddSingleton(new TestRole(role));
            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = "TestRole";
                options.DefaultChallengeScheme = "TestRole";
                options.DefaultForbidScheme = "TestRole";
            }).AddScheme<AuthenticationSchemeOptions, TestRoleHandler>("TestRole", _ => { });
        });
    }

    public sealed record TestRole(string Name);
    public sealed class TestRoleHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger,
        UrlEncoder encoder, TestRole role, MediFlowDbContext db) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var permissions = SeededPermissions(db, role.Name);
            var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()), new(ClaimTypes.Role, role.Name) };
            claims.AddRange(permissions.Select(p => new Claim(MediFlowClaimTypes.Permission, p)));
            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestRole"));
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, "TestRole")));
        }
    }
}
