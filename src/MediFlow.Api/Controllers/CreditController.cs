using System.Security.Claims;
using MediFlow.Application.Sales;
using MediFlow.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace MediFlow.Api.Controllers;

[ApiController]
[Route("api/credit")]
[Authorize(Policy = PermissionCodes.PaymentsReceive)]
public sealed class CreditController(ICreditService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct) => Ok(await service.ListAsync(ct));
    [HttpGet("repayments")]
    public async Task<IActionResult> History(CancellationToken ct) => Ok(await service.HistoryAsync(ct));
    [HttpPost("{saleId:guid}/repayments")]
    public async Task<IActionResult> Receive(Guid saleId, RepaymentRequest request, CancellationToken ct)
    {
        try { return Ok(await service.ReceiveAsync(saleId, request, Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!), ct)); }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (ArgumentException e) { return BadRequest(new ProblemDetails { Detail = e.Message }); }
        catch (InvalidOperationException e) { return Conflict(new ProblemDetails { Detail = e.Message }); }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        { return Conflict(new ProblemDetails { Detail = "Payment already recorded or changed. Refresh before retrying." }); }
    }
}
