using MediFlow.Application.Identity;
using MediFlow.Domain.Auditing;
using MediFlow.Domain.Identity;
using MediFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MediFlow.Infrastructure.Identity;

public sealed class IdentityService(MediFlowDbContext dbContext, IPasswordHasher passwordHasher, TimeProvider timeProvider)
    : IIdentityService
{
    public async Task<LoginResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var normalizedUsername = NormalizeUsername(request.Username);
        var user = await dbContext.Users
            .Include(item => item.Role)
            .ThenInclude(role => role.RolePermissions)
            .ThenInclude(item => item.Permission)
            .SingleOrDefaultAsync(item => item.Username == normalizedUsername, cancellationToken);

        if (user is null)
        {
            return new LoginResult(null, LoginFailure.InvalidCredentials);
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        if (!user.IsActive)
        {
            return new LoginResult(null, LoginFailure.Inactive);
        }

        if (user.IsLocked(utcNow))
        {
            return new LoginResult(null, LoginFailure.Locked);
        }

        if (!passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            user.RecordFailedLogin(utcNow);
            await dbContext.SaveChangesAsync(cancellationToken);
            return new LoginResult(null, LoginFailure.InvalidCredentials);
        }

        user.RecordSuccessfulLogin(utcNow);
        await dbContext.SaveChangesAsync(cancellationToken);
        return new LoginResult(ToAuthenticatedUser(user), LoginFailure.None);
    }

    public async Task<IReadOnlyCollection<UserSummary>> ListUsersAsync(CancellationToken cancellationToken)
    {
        return await dbContext.Users
            .AsNoTracking()
            .OrderBy(item => item.FullName)
            .Select(item => new UserSummary(item.Id, item.Username, item.FullName, item.Role.Name, item.IsActive))
            .ToListAsync(cancellationToken);
    }

    public async Task<AuthenticatedUser?> ValidateSessionAsync(Guid userId, int sessionVersion, CancellationToken cancellationToken)
    {
        var user = await dbContext.Users.AsNoTracking()
            .Include(item => item.Role).ThenInclude(role => role.RolePermissions).ThenInclude(item => item.Permission)
            .SingleOrDefaultAsync(item => item.Id == userId && item.IsActive && item.SessionVersion == sessionVersion, cancellationToken);
        return user is null ? null : ToAuthenticatedUser(user);
    }

    public async Task<UserSummary> CreateUserAsync(CreateUserRequest request, Guid actorUserId, CancellationToken cancellationToken)
    {
        ValidateNewUser(request);
        var username = NormalizeUsername(request.Username);
        if (await dbContext.Users.AnyAsync(item => item.Username == username, cancellationToken))
        {
            throw new InvalidOperationException("Username is already in use.");
        }

        var role = await dbContext.Roles.SingleOrDefaultAsync(item => item.Name == request.Role, cancellationToken)
            ?? throw new ArgumentException("Role is not valid.", nameof(request));
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var user = new User(Guid.NewGuid(), username, request.FullName.Trim(), passwordHasher.Hash(request.Password), role.Id, utcNow);
        dbContext.Users.Add(user);
        dbContext.AuditEvents.Add(new AuditEvent(Guid.NewGuid(), actorUserId, "user.created", "User", user.Id.ToString(), null, utcNow));
        await dbContext.SaveChangesAsync(cancellationToken);

        return new UserSummary(user.Id, user.Username, user.FullName, role.Name, user.IsActive);
    }

    public async Task SetUserActiveAsync(Guid userId, bool isActive, Guid actorUserId, CancellationToken cancellationToken)
    {
        if (userId == actorUserId && !isActive)
        {
            throw new InvalidOperationException("Administrators cannot deactivate their own active session.");
        }

        var user = await dbContext.Users.SingleOrDefaultAsync(item => item.Id == userId, cancellationToken)
            ?? throw new KeyNotFoundException("User was not found.");
        if (isActive)
        {
            user.Activate();
        }
        else
        {
            user.Deactivate();
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        dbContext.AuditEvents.Add(new AuditEvent(Guid.NewGuid(), actorUserId, isActive ? "user.activated" : "user.deactivated", "User", user.Id.ToString(), null, utcNow));
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static string NormalizeUsername(string username) => username.Trim().ToLowerInvariant();

    private static void ValidateNewUser(CreateUserRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Username) || request.Username.Trim().Length is < 3 or > 64)
        {
            throw new ArgumentException("Username must contain 3 to 64 characters.", nameof(request));
        }

        if (string.IsNullOrWhiteSpace(request.FullName) || request.FullName.Trim().Length > 160)
        {
            throw new ArgumentException("Full name is required and cannot exceed 160 characters.", nameof(request));
        }

        if (request.Password.Length < 12)
        {
            throw new ArgumentException("Password must contain at least 12 characters.", nameof(request));
        }
    }

    private static AuthenticatedUser ToAuthenticatedUser(User user) => new(
        user.Id,
        user.Username,
        user.FullName,
        user.Role.Name,
        user.Role.RolePermissions.Select(item => item.Permission.Code).Order().ToArray(), user.SessionVersion);
}

