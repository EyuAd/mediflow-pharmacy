using System.Security.Claims;
using MediFlow.Application.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace MediFlow.Api.Security;

public sealed class SessionCookieEvents(IIdentityService identityService) : CookieAuthenticationEvents
{
    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        var principal = context.Principal;
        AuthenticatedUser? user = null;
        if (Guid.TryParse(principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            && int.TryParse(principal?.FindFirstValue(MediFlowClaimTypes.SessionVersion), out var version))
        {
            user = await identityService.ValidateSessionAsync(id, version, context.HttpContext.RequestAborted);
        }
        if (user is null)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return;
        }
        // Always use current permissions, including after a role's grants change.
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Username),
            new(ClaimTypes.GivenName, user.FullName),
            new(ClaimTypes.Role, user.Role),
            new(MediFlowClaimTypes.SessionVersion, user.SessionVersion.ToString(System.Globalization.CultureInfo.InvariantCulture)),
        };
        claims.AddRange(user.Permissions.Select(permission => new Claim(MediFlowClaimTypes.Permission, permission)));
        context.ReplacePrincipal(new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));
    }

    public override Task RedirectToLogin(RedirectContext<CookieAuthenticationOptions> context)
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    }

    public override Task RedirectToAccessDenied(RedirectContext<CookieAuthenticationOptions> context)
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    }
}
