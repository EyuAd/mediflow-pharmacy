using System.Security.Claims;
using MediFlow.Application.Returns;
using MediFlow.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediFlow.Api.Controllers;

[ApiController]
[Route("api/returns")]
[Authorize]
public sealed class ReturnsController(IReturnService returnService) : ControllerBase
{
    [HttpGet("eligible-sales")]
    [Authorize(Policy = PermissionCodes.ReturnsApprove)]
    public async Task<ActionResult<IReadOnlyCollection<ReturnableSaleSummary>>> ListEligibleSales(CancellationToken cancellationToken) =>
        Ok(await returnService.ListReturnableSalesAsync(cancellationToken));

    [HttpPost("approve")]
    [Authorize(Policy = PermissionCodes.ReturnsApprove)]
    public async Task<ActionResult<SaleReturnSummary>> Approve(ApproveReturnRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var approved = await returnService.ApproveAsync(request, CurrentUserId(), cancellationToken);
            return Created($"/api/returns/{approved.Id}", approved);
        }
        catch (ArgumentException exception) { return ValidationError(exception.Message); }
        catch (InvalidOperationException exception) { return Conflict(new ProblemDetails { Title = "Return cannot be approved", Detail = exception.Message, Status = 409 }); }
    }

    [HttpGet("approved")]
    [Authorize(Policy = PermissionCodes.ReturnsExecute)]
    public async Task<ActionResult<IReadOnlyCollection<SaleReturnSummary>>> ListApproved(CancellationToken cancellationToken) =>
        Ok(await returnService.ListApprovedAsync(cancellationToken));

    [HttpPost("{returnId:guid}/execute")]
    [Authorize(Policy = PermissionCodes.ReturnsExecute)]
    public async Task<ActionResult<SaleReturnSummary>> Execute(Guid returnId, ExecuteReturnRequest request, CancellationToken cancellationToken)
    {
        try { return Ok(await returnService.ExecuteAsync(returnId, request, CurrentUserId(), cancellationToken)); }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (ArgumentException exception) { return ValidationError(exception.Message); }
        catch (InvalidOperationException exception) { return Conflict(new ProblemDetails { Title = "Return cannot be executed", Detail = exception.Message, Status = 409 }); }
    }

    private Guid CurrentUserId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private BadRequestObjectResult ValidationError(string message) => BadRequest(new ValidationProblemDetails(new Dictionary<string, string[]> { ["request"] = [message] }));
}
