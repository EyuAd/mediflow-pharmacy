namespace MediFlow.Application.Identity;

public sealed record LoginRequest(string Username, string Password);

public sealed record CreateUserRequest(string Username, string FullName, string Password, string Role);

public sealed record UserSummary(Guid Id, string Username, string FullName, string Role, bool IsActive);

public sealed record AuthenticatedUser(Guid Id, string Username, string FullName, string Role, IReadOnlyCollection<string> Permissions, int SessionVersion = 1);

public enum LoginFailure
{
    None,
    InvalidCredentials,
    Inactive,
    Locked,
}

public sealed record LoginResult(AuthenticatedUser? User, LoginFailure Failure)
{
    public bool Succeeded => User is not null;
}

