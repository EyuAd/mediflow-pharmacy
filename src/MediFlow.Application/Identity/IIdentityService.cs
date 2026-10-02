namespace MediFlow.Application.Identity;

public interface IIdentityService
{
    Task<LoginResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken);

    Task<AuthenticatedUser?> ValidateSessionAsync(Guid userId, int sessionVersion, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<UserSummary>> ListUsersAsync(CancellationToken cancellationToken);

    Task<UserSummary> CreateUserAsync(CreateUserRequest request, Guid actorUserId, CancellationToken cancellationToken);

    Task SetUserActiveAsync(Guid userId, bool isActive, Guid actorUserId, CancellationToken cancellationToken);
}

