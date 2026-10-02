using MediFlow.Domain.Identity;

namespace MediFlow.Domain.Tests;

public sealed class UserTests
{
    private static readonly DateTime UtcNow = new(2026, 9, 12, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void FiveFailedLoginsLockAccountForFifteenMinutes()
    {
        var user = CreateUser();

        for (var attempt = 0; attempt < 5; attempt++)
        {
            user.RecordFailedLogin(UtcNow);
        }

        Assert.True(user.IsLocked(UtcNow.AddMinutes(14)));
        Assert.False(user.IsLocked(UtcNow.AddMinutes(16)));
    }

    [Fact]
    public void SuccessfulLoginClearsPreviousFailures()
    {
        var user = CreateUser();
        user.RecordFailedLogin(UtcNow);

        user.RecordSuccessfulLogin(UtcNow.AddMinutes(1));

        Assert.Equal(0, user.FailedLoginAttempts);
        Assert.Null(user.LockedUntilUtc);
        Assert.Equal(UtcNow.AddMinutes(1), user.LastLoginAtUtc);
    }

    [Fact]
    public void DeactivationDoesNotDeleteUserIdentity()
    {
        var user = CreateUser();

        user.Deactivate();

        Assert.False(user.IsActive);
        Assert.NotEqual(Guid.Empty, user.Id);
        Assert.Equal(2, user.SessionVersion);
        user.Activate();
        Assert.Equal(2, user.SessionVersion);
    }

    [Fact]
    public void PasswordRecoveryActivatesUserAndClearsLoginLock()
    {
        var user = CreateUser();
        user.Deactivate();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            user.RecordFailedLogin(UtcNow);
        }

        user.ResetPassword("new-hash");
        user.Activate();

        Assert.Equal("new-hash", user.PasswordHash);
        Assert.True(user.IsActive);
        Assert.Equal(0, user.FailedLoginAttempts);
        Assert.Null(user.LockedUntilUtc);
        Assert.Equal(3, user.SessionVersion);
    }

    private static User CreateUser() => new(Guid.NewGuid(), "pharmacist", "Test Pharmacist", "hash", Guid.NewGuid(), UtcNow);
}
