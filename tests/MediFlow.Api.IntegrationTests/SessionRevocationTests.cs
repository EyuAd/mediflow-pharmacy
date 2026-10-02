using System.Net;
using System.Net.Http.Json;
using MediFlow.Application.Identity;
using MediFlow.Domain.Identity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MediFlow.Api.IntegrationTests;

public sealed class SessionRevocationTests
{
    [Theory]
    [InlineData("deactivate")]
    [InlineData("reset-password")]
    [InlineData("deactivate-reactivate")]
    public async Task PreviouslyIssuedCookieCannotBeUsedAfterRevocation(string operation)
    {
        await using var factory = new CookieFactory();
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        var login = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("test", "synthetic-password"));
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/me")).StatusCode);
        if (operation == "deactivate") factory.Identity.Active = false;
        else if (operation == "reset-password") factory.Identity.Version++;
        else { factory.Identity.Active = false; factory.Identity.Version++; factory.Identity.Active = true; }
        var rejected = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, rejected.StatusCode);
        Assert.Contains(rejected.Headers.GetValues("Set-Cookie"), value => value.Contains("expires=Thu, 01 Jan 1970"));
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/backups/schedule")).StatusCode);
        if (factory.Identity.Active)
        {
            Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("test", "synthetic-password"))).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/me")).StatusCode);
        }
    }

    [Fact]
    public async Task CurrentPermissionsAreUsedInsteadOfStaleCookieClaims()
    {
        await using var factory = new CookieFactory();
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("test", "synthetic-password"));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/backups/schedule")).StatusCode);
        factory.Identity.Permissions = [];
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/backups/schedule")).StatusCode);
    }

    [Fact]
    public async Task SecureInstallationRejectsHttpAndIssuesSecureCookies()
    {
        await using var factory = new CookieFactory();
        using var plain = factory.CreateClient(new() { BaseAddress = new Uri("http://localhost"), AllowAutoRedirect = false });
        Assert.Equal(HttpStatusCode.BadRequest, (await plain.PostAsJsonAsync("/api/auth/login", new LoginRequest("test", "synthetic-password"))).StatusCode);
        using var secure = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        var login = await secure.PostAsJsonAsync("/api/auth/login", new LoginRequest("test", "synthetic-password"));
        var cookie = Assert.Single(login.Headers.GetValues("Set-Cookie"));
        Assert.Contains("secure", cookie);
        Assert.Contains("httponly", cookie);
        Assert.Contains("samesite=strict", cookie);
    }

    private sealed class CookieFactory : WebApplicationFactory<Program>
    {
        public MutableIdentity Identity { get; } = new();
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?> { ["Network:RequireHttps"] = "true", ["Backup:ScheduleEnabled"] = "false" }));
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IIdentityService>();
                services.AddSingleton<IIdentityService>(Identity);
            });
        }
    }

    private sealed class MutableIdentity : IIdentityService
    {
        public bool Active { get; set; } = true;
        public int Version { get; set; } = 1;
        public string[] Permissions { get; set; } = [PermissionCodes.BackupCreate];
        private readonly Guid _id = Guid.NewGuid();
        private AuthenticatedUser User => new(_id, "test", "Synthetic Admin", RoleNames.Admin, Permissions, Version);
        public Task<LoginResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken) => Task.FromResult(new LoginResult(Active ? User : null, Active ? LoginFailure.None : LoginFailure.Inactive));
        public Task<AuthenticatedUser?> ValidateSessionAsync(Guid userId, int sessionVersion, CancellationToken cancellationToken) => Task.FromResult(Active && userId == _id && sessionVersion == Version ? User : null);
        public Task<IReadOnlyCollection<UserSummary>> ListUsersAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<UserSummary> CreateUserAsync(CreateUserRequest request, Guid actorUserId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task SetUserActiveAsync(Guid userId, bool isActive, Guid actorUserId, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
