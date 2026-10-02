using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using MediFlow.Api.Security;
using MediFlow.Domain.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MediFlow.Api.IntegrationTests;

public sealed class WorkflowPermissionTests
{
    [Theory]
    [InlineData(RoleNames.Cashier, "/api/sales/11111111-1111-1111-1111-111111111111/cancel", true)]
    [InlineData(RoleNames.Pharmacist, "/api/credit", false)]
    [InlineData(RoleNames.Pharmacist, "/api/credit/repayments", false)]
    [InlineData(RoleNames.Pharmacist, "/api/credit/11111111-1111-1111-1111-111111111111/repayments", true)]
    [InlineData(RoleNames.Cashier, "/api/backups/schedule", false)]
    [InlineData(RoleNames.Cashier, "/api/sales/drafts", true)]
    [InlineData(RoleNames.Cashier, "/api/sales/11111111-1111-1111-1111-111111111111/submit", true)]
    [InlineData(RoleNames.Cashier, "/api/catalogue/medicines", true)]
    [InlineData(RoleNames.Cashier, "/api/reports/stock", false)]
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
        UrlEncoder encoder, TestRole role) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var permissions = role.Name switch
            {
                RoleNames.Admin => PermissionCodes.All.ToArray(),
                RoleNames.Cashier => [PermissionCodes.StockView, PermissionCodes.PaymentsReceive, PermissionCodes.ReturnsExecute],
                _ => new[] { PermissionCodes.SalesPrepare, PermissionCodes.SalesSubmit, PermissionCodes.StockView },
            };
            var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()), new(ClaimTypes.Role, role.Name) };
            claims.AddRange(permissions.Select(p => new Claim(MediFlowClaimTypes.Permission, p)));
            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestRole"));
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, "TestRole")));
        }
    }
}
