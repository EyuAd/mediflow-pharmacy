using MediFlow.Infrastructure.Identity;

namespace MediFlow.Api.IntegrationTests;

public sealed class PasswordHasherTests
{
    private readonly Argon2PasswordHasher _hasher = new();

    [Fact]
    public void HashAndVerifyUseArgon2IdWithUniqueSalts()
    {
        const string password = "A-safe-development-password";

        var first = _hasher.Hash(password);
        var second = _hasher.Hash(password);

        Assert.StartsWith("argon2id$1$", first, StringComparison.Ordinal);
        Assert.NotEqual(first, second);
        Assert.True(_hasher.Verify(password, first));
        Assert.False(_hasher.Verify("wrong-password", first));
    }

    [Fact]
    public void VerifyRejectsMalformedHash()
    {
        Assert.False(_hasher.Verify("password", "not-a-valid-hash"));
    }
}

