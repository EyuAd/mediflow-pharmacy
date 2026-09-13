using MediFlow.Application.Auditing;
using MediFlow.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediFlow.Api.Controllers;

[ApiController]
[Route("api/audit")]
[Authorize(Policy = PermissionCodes.AuditView)]
public sealed class AuditController(IAuditService auditService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<AuditEntrySummary>>> List([FromQuery] string? search, [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken cancellationToken)
    {
        try { return Ok(await auditService.ListAsync(search, from, to, cancellationToken)); }
        catch (ArgumentException exception) { return BadRequest(new ValidationProblemDetails(new Dictionary<string, string[]> { ["dateRange"] = [exception.Message] })); }
    }
}
