using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MediFlow.Api.IntegrationTests;

public sealed class AuthorizationBoundaryTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public AuthorizationBoundaryTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task AnonymousUserCannotListUsers()
    {
        using var response = await _client.GetAsync("/api/users");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AnonymousUserCannotReadMedicineCatalogue()
    {
        using var response = await _client.GetAsync("/api/catalogue/medicines");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/suppliers")]
    [InlineData("/api/purchases")]
    [InlineData("/api/stock/batches")]
    [InlineData("/api/stock/adjustments")]
    public async Task AnonymousUserCannotReadInventoryEndpoints(string path)
    {
        using var response = await _client.GetAsync(path);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/patients")]
    [InlineData("/api/prescriptions")]
    public async Task AnonymousUserCannotReadClinicalEndpoints(string path)
    {
        using var response = await _client.GetAsync(path);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/sales/drafts")]
    [InlineData("/api/sales/queue")]
    [InlineData("/api/credit")]
    [InlineData("/api/credit/repayments")]
    [InlineData("/api/sales/11111111-1111-1111-1111-111111111111/receipt")]
    public async Task AnonymousUserCannotReadSalesEndpoints(string path)
    {
        using var response = await _client.GetAsync(path);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/returns/eligible-sales")]
    [InlineData("/api/returns/approved")]
    public async Task AnonymousUserCannotReadReturnEndpoints(string path)
    {
        using var response = await _client.GetAsync(path);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AnonymousUserCannotReadFinancialReport()
    {
        using var response = await _client.GetAsync("/api/reports/financial?from=2026-09-01&to=2026-09-30");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/reports/inventory")]
    [InlineData("/api/reports/stock")]
    [InlineData("/api/audit")]
    [InlineData("/api/backups")]
    [InlineData("/api/backups/schedule")]
    public async Task AnonymousUserCannotReadAdministrativeOperations(string path)
    {
        using var response = await _client.GetAsync(path);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AnonymousUserCannotCreateBackup()
    {
        using var response = await _client.PostAsJsonAsync("/api/backups", new { reason = "scheduled backup" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
