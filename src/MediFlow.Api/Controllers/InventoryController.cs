using System.Security.Claims;
using MediFlow.Application.Inventory;
using MediFlow.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediFlow.Api.Controllers;

[ApiController]
[Route("api")]
[Authorize]
public sealed class InventoryController(IInventoryService inventoryService) : ControllerBase
{
    [HttpGet("suppliers")]
    [Authorize(Policy = PermissionCodes.PurchasesManage)]
    public async Task<ActionResult<IReadOnlyCollection<SupplierSummary>>> ListSuppliers([FromQuery] bool includeInactive, CancellationToken cancellationToken)
    {
        return Ok(await inventoryService.ListSuppliersAsync(includeInactive, cancellationToken));
    }

    [HttpPost("suppliers")]
    [Authorize(Policy = PermissionCodes.PurchasesManage)]
    public async Task<ActionResult<SupplierSummary>> CreateSupplier(CreateSupplierRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await inventoryService.CreateSupplierAsync(request, CurrentUserId(), cancellationToken);
            return Created($"/api/suppliers/{created.Id}", created);
        }
        catch (ArgumentException exception)
        {
            return ValidationError(exception.Message);
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new { message = exception.Message });
        }
    }

    [HttpGet("purchases")]
    [Authorize(Policy = PermissionCodes.PurchasesManage)]
    public async Task<ActionResult<IReadOnlyCollection<PurchaseSummary>>> ListPurchases(CancellationToken cancellationToken)
    {
        return Ok(await inventoryService.ListPurchasesAsync(cancellationToken));
    }

    [HttpPost("purchases/receive")]
    [Authorize(Policy = PermissionCodes.PurchasesManage)]
    public async Task<ActionResult<PurchaseSummary>> ReceivePurchase(ReceivePurchaseRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await inventoryService.ReceivePurchaseAsync(request, CurrentUserId(), cancellationToken);
            return Created($"/api/purchases/{created.Id}", created);
        }
        catch (ArgumentException exception)
        {
            return ValidationError(exception.Message);
        }
        catch (OverflowException)
        {
            return ValidationError("Purchase total is too large.");
        }
    }

    [HttpGet("stock/batches")]
    [Authorize(Policy = PermissionCodes.StockView)]
    public async Task<ActionResult<IReadOnlyCollection<BatchStockSummary>>> ListBatchStock(CancellationToken cancellationToken)
    {
        return Ok(await inventoryService.ListBatchStockAsync(cancellationToken));
    }

    [HttpGet("stock/adjustments")]
    [Authorize(Policy = PermissionCodes.StockAdjust)]
    public async Task<ActionResult<IReadOnlyCollection<StockAdjustmentSummary>>> ListStockAdjustments(CancellationToken cancellationToken) =>
        Ok(await inventoryService.ListStockAdjustmentsAsync(cancellationToken));

    [HttpPost("stock/adjustments")]
    [Authorize(Policy = PermissionCodes.StockAdjust)]
    public async Task<ActionResult<StockAdjustmentSummary>> CreateStockAdjustment(CreateStockAdjustmentRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await inventoryService.CreateStockAdjustmentAsync(request, CurrentUserId(), cancellationToken);
            return Created($"/api/stock/adjustments/{created.Id}", created);
        }
        catch (ArgumentException exception)
        {
            return ValidationError(exception.Message);
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new ProblemDetails { Title = "Stock cannot be adjusted", Detail = exception.Message, Status = StatusCodes.Status409Conflict });
        }
    }

    private Guid CurrentUserId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private BadRequestObjectResult ValidationError(string message) => BadRequest(new ValidationProblemDetails(
        new Dictionary<string, string[]> { ["request"] = [message] }));
}
