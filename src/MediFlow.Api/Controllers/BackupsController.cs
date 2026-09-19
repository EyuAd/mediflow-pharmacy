using System.Security.Claims;
using MediFlow.Application.Backups;
using MediFlow.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediFlow.Api.Controllers;

[ApiController]
[Route("api/backups")]
[Authorize]
public sealed class BackupsController(IBackupService backupService, MediFlow.Api.Backups.BackupScheduleState schedule) : ControllerBase
{
    [HttpGet("schedule")]
    [Authorize(Policy = PermissionCodes.BackupCreate)]
    public IActionResult Schedule() => Ok(schedule.Current);

    [HttpGet]
    [Authorize(Policy = PermissionCodes.BackupCreate)]
    public async Task<ActionResult<IReadOnlyCollection<BackupSummary>>> List(CancellationToken cancellationToken) =>
        Ok(await backupService.ListAsync(cancellationToken));

    [HttpPost]
    [Authorize(Policy = PermissionCodes.BackupCreate)]
    public async Task<ActionResult<BackupSummary>> Create(CreateBackupRequest request, CancellationToken cancellationToken)
    {
        try { return Ok(await backupService.CreateAsync(request, CurrentUserId(), cancellationToken)); }
        catch (ArgumentException exception) { return ValidationError(exception.Message); }
        catch (InvalidOperationException exception) { return Problem(exception.Message, statusCode: StatusCodes.Status503ServiceUnavailable); }
    }

    [HttpPost("{backupId}/verify")]
    [Authorize(Policy = PermissionCodes.BackupRestore)]
    public async Task<ActionResult<BackupSummary>> Verify(string backupId, VerifyBackupRequest request, CancellationToken cancellationToken)
    {
        try { return Ok(await backupService.VerifyAsync(backupId, request, CurrentUserId(), cancellationToken)); }
        catch (ArgumentException exception) { return ValidationError(exception.Message); }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (FileNotFoundException exception) { return NotFound(new { message = exception.Message }); }
        catch (InvalidDataException exception) { return Conflict(new { message = exception.Message }); }
        catch (InvalidOperationException exception) { return Problem(exception.Message, statusCode: StatusCodes.Status503ServiceUnavailable); }
    }

    [HttpGet("{backupId}/download")]
    [Authorize(Policy = PermissionCodes.BackupCreate)]
    public async Task<IActionResult> Download(string backupId, CancellationToken cancellationToken)
    {
        try
        {
            var backup = await backupService.GetDownloadAsync(backupId, cancellationToken);
            return PhysicalFile(backup.FilePath, "application/octet-stream", backup.FileName, enableRangeProcessing: true);
        }
        catch (ArgumentException exception) { return ValidationError(exception.Message); }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (FileNotFoundException exception) { return NotFound(new { message = exception.Message }); }
    }

    private Guid CurrentUserId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private BadRequestObjectResult ValidationError(string message) => BadRequest(new ValidationProblemDetails(new Dictionary<string, string[]> { ["request"] = [message] }));
}
