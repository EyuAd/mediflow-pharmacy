using System.Security.Claims;
using MediFlow.Application.Catalogue;
using MediFlow.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediFlow.Api.Controllers;

[ApiController]
[Route("api/catalogue")]
[Authorize]
public sealed class CatalogueController(ICatalogueService catalogueService) : ControllerBase
{
    [HttpGet("categories")]
    [Authorize(Policy = PermissionCodes.StockView)]
    public async Task<ActionResult<IReadOnlyCollection<CategorySummary>>> ListCategories(
        [FromQuery] bool includeInactive,
        CancellationToken cancellationToken)
    {
        return Ok(await catalogueService.ListCategoriesAsync(includeInactive, cancellationToken));
    }

    [HttpPost("categories")]
    [Authorize(Policy = PermissionCodes.CatalogueManage)]
    public async Task<ActionResult<CategorySummary>> CreateCategory(CreateCategoryRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await catalogueService.CreateCategoryAsync(request, CurrentUserId(), cancellationToken);
            return Created($"/api/catalogue/categories/{created.Id}", created);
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

    [HttpGet("medicines")]
    [Authorize(Policy = PermissionCodes.StockView)]
    public async Task<ActionResult<IReadOnlyCollection<MedicineSummary>>> ListMedicines(
        [FromQuery] string? search,
        [FromQuery] bool includeInactive,
        CancellationToken cancellationToken)
    {
        return Ok(await catalogueService.ListMedicinesAsync(search, includeInactive, cancellationToken));
    }

    [HttpPost("medicines")]
    [Authorize(Policy = PermissionCodes.CatalogueManage)]
    public async Task<ActionResult<MedicineSummary>> CreateMedicine(SaveMedicineRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await catalogueService.CreateMedicineAsync(request, CurrentUserId(), cancellationToken);
            return Created($"/api/catalogue/medicines/{created.Id}", created);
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

    [HttpPut("medicines/{medicineId:guid}")]
    [Authorize(Policy = PermissionCodes.CatalogueManage)]
    public async Task<ActionResult<MedicineSummary>> UpdateMedicine(Guid medicineId, SaveMedicineRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await catalogueService.UpdateMedicineAsync(medicineId, request, CurrentUserId(), cancellationToken));
        }
        catch (ArgumentException exception)
        {
            return ValidationError(exception.Message);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new { message = exception.Message });
        }
    }

    [HttpPut("medicines/{medicineId:guid}/active")]
    [Authorize(Policy = PermissionCodes.CatalogueManage)]
    public async Task<IActionResult> SetMedicineActive(Guid medicineId, SetMedicineActiveRequest request, CancellationToken cancellationToken)
    {
        try
        {
            await catalogueService.SetMedicineActiveAsync(medicineId, request.IsActive, CurrentUserId(), cancellationToken);
            return NoContent();
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    private Guid CurrentUserId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private BadRequestObjectResult ValidationError(string message) => BadRequest(new ValidationProblemDetails(
        new Dictionary<string, string[]> { ["request"] = [message] }));
}

public sealed record SetMedicineActiveRequest(bool IsActive);
