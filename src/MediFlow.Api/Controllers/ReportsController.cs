using MediFlow.Application.Reports;
using MediFlow.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediFlow.Api.Controllers;

[ApiController]
[Route("api/reports")]
[Authorize]
public sealed class ReportsController(IReportService reportService, TimeProvider timeProvider) : ControllerBase
{
    [HttpGet("financial")]
    [Authorize(Policy = PermissionCodes.ReportsFinancialView)]
    public async Task<ActionResult<FinancialReport>> Financial([FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime.AddHours(3));
        try { return Ok(await reportService.GetFinancialReportAsync(from ?? today, to ?? today, cancellationToken)); }
        catch (ArgumentException exception) { return BadRequest(new ValidationProblemDetails(new Dictionary<string, string[]> { ["dateRange"] = [exception.Message] })); }
    }

    [HttpGet("inventory")]
    [Authorize(Policy = PermissionCodes.ReportsFinancialView)]
    public async Task<ActionResult<InventoryReport>> Inventory(CancellationToken cancellationToken) =>
        Ok(await reportService.GetInventoryReportAsync(cancellationToken));

    [HttpGet("stock")]
    [Authorize(Policy = PermissionCodes.ReportsFinancialView)]
    public async Task<ActionResult<CurrentStockReport>> Stock([FromQuery] string? productKind, [FromQuery] bool includeZeroStock, CancellationToken cancellationToken)
    {
        try { return Ok(await reportService.GetCurrentStockReportAsync(productKind, includeZeroStock, cancellationToken)); }
        catch (ArgumentException exception) { return BadRequest(new { message = exception.Message }); }
    }
}
