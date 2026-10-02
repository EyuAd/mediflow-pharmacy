namespace MediFlow.Domain.Identity;

public sealed class User
{
    private User()
    {
    }

    public User(Guid id, string username, string fullName, string passwordHash, Guid roleId, DateTime createdAtUtc)
    {
        Id = id;
        Username = username;
        FullName = fullName;
        PasswordHash = passwordHash;
        RoleId = roleId;
        CreatedAtUtc = createdAtUtc;
        IsActive = true;
    }

    public Guid Id { get; private set; }

    public string Username { get; private set; } = string.Empty;

    public string FullName { get; private set; } = string.Empty;

    public string PasswordHash { get; private set; } = string.Empty;

    public Guid RoleId { get; private set; }

    public Role Role { get; private set; } = null!;

    public bool IsActive { get; private set; }

    public int SessionVersion { get; private set; } = 1;

    public int FailedLoginAttempts { get; private set; }

    public DateTime? LockedUntilUtc { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime? LastLoginAtUtc { get; private set; }

    public bool IsLocked(DateTime utcNow) => LockedUntilUtc > utcNow;

    public void RecordSuccessfulLogin(DateTime utcNow)
    {
        FailedLoginAttempts = 0;
        LockedUntilUtc = null;
        LastLoginAtUtc = utcNow;
    }

    public void RecordFailedLogin(DateTime utcNow)
    {
        FailedLoginAttempts++;
        if (FailedLoginAttempts >= 5)
        {
            LockedUntilUtc = utcNow.AddMinutes(15);
            FailedLoginAttempts = 0;
        }
    }

    public void Deactivate()
    {
        IsActive = false;
        SessionVersion = checked(SessionVersion + 1);
    }

    public void Activate() => IsActive = true;

    public void ResetPassword(string passwordHash)
    {
        PasswordHash = passwordHash;
        SessionVersion = checked(SessionVersion + 1);
        FailedLoginAttempts = 0;
        LockedUntilUtc = null;
    }
}

