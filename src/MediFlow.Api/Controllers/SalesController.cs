using System.Security.Claims;
using MediFlow.Api.Security;
using MediFlow.Application.Sales;
using MediFlow.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediFlow.Api.Controllers;

[ApiController]
[Route("api")]
[Authorize]
public sealed class SalesController(ISalesService salesService) : ControllerBase
{
    [HttpGet("sales/drafts")]
    [Authorize(Policy = PermissionCodes.SalesPrepare)]
    public async Task<ActionResult<IReadOnlyCollection<SaleSummary>>> ListDrafts(CancellationToken cancellationToken) =>
        Ok(await salesService.ListMyDraftsAsync(CurrentUserId(), User.IsInRole(RoleNames.Admin), cancellationToken));

    [HttpPost("sales/drafts")]
    [Authorize(Policy = PermissionCodes.SalesPrepare)]
    public async Task<ActionResult<SaleSummary>> CreateDraft(CreateDraftSaleRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var sale = await salesService.CreateDraftAsync(request, CurrentUserId(), cancellationToken);
            return Created($"/api/sales/{sale.Id}", sale);
        }
        catch (ArgumentException exception)
        {
            return ValidationError(exception.Message);
        }
    }

    [HttpPost("sales/{saleId:guid}/submit")]
    [Authorize(Policy = PermissionCodes.SalesSubmit)]
    public async Task<ActionResult<SaleSummary>> Submit(Guid saleId, SubmitSaleRequest request, CancellationToken cancellationToken)
    {
        if (request.Overrides is { Count: > 0 } && !User.HasClaim(MediFlowClaimTypes.Permission, PermissionCodes.PrescriptionOverride))
        {
            return Forbid();
        }

        try
        {
            return Ok(await salesService.SubmitAsync(saleId, request, CurrentUserId(), User.IsInRole(RoleNames.Admin), cancellationToken));
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (ArgumentException exception)
        {
            return ValidationError(exception.Message);
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new ProblemDetails { Title = "Sale cannot be submitted", Detail = exception.Message, Status = StatusCodes.Status409Conflict });
        }
    }

    [HttpGet("sales/queue")]
    [Authorize(Policy = PermissionCodes.PaymentsReceive)]
    public async Task<ActionResult<IReadOnlyCollection<SaleSummary>>> ListCashierQueue(CancellationToken cancellationToken) =>
        Ok(await salesService.ListCashierQueueAsync(cancellationToken));

    private Guid CurrentUserId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private BadRequestObjectResult ValidationError(string message) => BadRequest(new ValidationProblemDetails(
        new Dictionary<string, string[]> { ["request"] = [message] }));
}
