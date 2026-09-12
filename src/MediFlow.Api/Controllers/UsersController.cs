using System.Security.Claims;
using MediFlow.Application.Identity;
using MediFlow.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediFlow.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Policy = PermissionCodes.UsersManage)]
public sealed class UsersController(IIdentityService identityService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<UserSummary>>> List(CancellationToken cancellationToken)
    {
        return Ok(await identityService.ListUsersAsync(cancellationToken));
    }

    [HttpPost]
    public async Task<ActionResult<UserSummary>> Create(CreateUserRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await identityService.CreateUserAsync(request, CurrentUserId(), cancellationToken);
            return CreatedAtAction(nameof(List), new { id = created.Id }, created);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new ValidationProblemDetails(
                new Dictionary<string, string[]> { ["request"] = [exception.Message] }));
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new { message = exception.Message });
        }
    }

    [HttpPut("{userId:guid}/active")]
    public async Task<IActionResult> SetActive(Guid userId, SetUserActiveRequest request, CancellationToken cancellationToken)
    {
        try
        {
            await identityService.SetUserActiveAsync(userId, request.IsActive, CurrentUserId(), cancellationToken);
            return NoContent();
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

    private Guid CurrentUserId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}

public sealed record SetUserActiveRequest(bool IsActive);
