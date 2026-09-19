using MediFlow.Api.Security;
using MediFlow.Application.Identity;
using MediFlow.Domain.Auditing;
using MediFlow.Domain.Identity;
using MediFlow.Infrastructure;
using MediFlow.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);
builder.Services.AddWindowsService(options => options.ServiceName = "MediFlow Pharmacy Server");

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();
builder.Services.AddSingleton<MediFlow.Api.Backups.BackupScheduleState>();
builder.Services.AddHostedService<MediFlow.Api.Backups.ScheduledBackupWorker>();
var connectionString = builder.Configuration.GetConnectionString("MediFlow");
if (!string.IsNullOrWhiteSpace(builder.Configuration["Database:Password"]))
{
    connectionString = new NpgsqlConnectionStringBuilder
    {
        Host = builder.Configuration["Database:Host"] ?? "localhost",
        Port = builder.Configuration.GetValue("Database:Port", 5432),
        Database = builder.Configuration["Database:Name"] ?? "mediflow",
        Username = builder.Configuration["Database:Username"] ?? "mediflow_app",
        Password = builder.Configuration["Database:Password"],
        Pooling = true,
    }.ConnectionString;
}
connectionString ??= "Host=localhost;Database=mediflow;Username=mediflow_app";
var backupDirectory = builder.Configuration["Backup:DirectoryPath"]
    ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MediFlow", "Backups");
builder.Services.AddMediFlowInfrastructure(connectionString, backupDirectory, builder.Configuration["Backup:PostgreSqlBinPath"]);
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "mediflow.session";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
        options.SlidingExpiration = true;
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });
builder.Services.AddAuthorization(options =>
{
    foreach (var permission in PermissionCodes.All)
    {
        options.AddPolicy(permission, policy => policy.RequireClaim(MediFlowClaimTypes.Permission, permission));
    }
});

var app = builder.Build();

if (args.Contains("--migrate", StringComparer.Ordinal))
{
    await using var scope = app.Services.CreateAsyncScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<MediFlowDbContext>();
    await dbContext.Database.MigrateAsync();
    Console.WriteLine("MediFlow database migrations completed successfully.");
    return;
}

if (args.Contains("--list-admins", StringComparer.Ordinal))
{
    await using var scope = app.Services.CreateAsyncScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<MediFlowDbContext>();
    var administrators = await dbContext.Users
        .AsNoTracking()
        .Include(user => user.Role)
        .Where(user => user.Role.Name == RoleNames.Admin)
        .OrderBy(user => user.Username)
        .Select(user => new { user.Username, user.FullName, user.IsActive })
        .ToListAsync();

    if (administrators.Count == 0)
    {
        Console.WriteLine("No MediFlow administrator accounts exist yet.");
    }
    else
    {
        Console.WriteLine("MediFlow administrator accounts:");
        foreach (var administrator in administrators)
        {
            Console.WriteLine($"- {administrator.Username} | {administrator.FullName} | {(administrator.IsActive ? "active" : "inactive")}");
        }
    }
    return;
}

if (args.Contains("--reset-admin-password", StringComparer.Ordinal))
{
    await using var scope = app.Services.CreateAsyncScope();
    var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
    var dbContext = scope.ServiceProvider.GetRequiredService<MediFlowDbContext>();
    var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
    var username = configuration["RecoveryAdmin:Username"]?.Trim().ToLowerInvariant();
    var password = configuration["RecoveryAdmin:Password"];
    if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password) || password.Length < 12)
    {
        throw new InvalidOperationException("RecoveryAdmin username and a password of at least 12 characters must be supplied through secure configuration.");
    }

    var administrator = await dbContext.Users
        .Include(user => user.Role)
        .SingleOrDefaultAsync(user => user.Username == username && user.Role.Name == RoleNames.Admin)
        ?? throw new InvalidOperationException("The requested MediFlow administrator account was not found.");
    administrator.ResetPassword(passwordHasher.Hash(password));
    administrator.Activate();
    dbContext.AuditEvents.Add(new AuditEvent(
        Guid.NewGuid(),
        null,
        "user.password_recovered",
        "User",
        administrator.Id.ToString(),
        "Local Windows server administrator recovery command.",
        DateTime.UtcNow));
    await dbContext.SaveChangesAsync();
    Console.WriteLine($"Password reset completed for MediFlow administrator '{administrator.Username}'.");
    return;
}

if (args.Contains("--bootstrap-admin", StringComparer.Ordinal))
{
    await using var scope = app.Services.CreateAsyncScope();
    var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
    var dbContext = scope.ServiceProvider.GetRequiredService<MediFlowDbContext>();
    await dbContext.Database.MigrateAsync();

    if (await dbContext.Users.Include(user => user.Role).AnyAsync(user => user.Role.Name == RoleNames.Admin))
    {
        Console.WriteLine("Administrator bootstrap skipped because an administrator already exists.");
        return;
    }

    var username = configuration["BootstrapAdmin:Username"];
    var fullName = configuration["BootstrapAdmin:FullName"];
    var password = configuration["BootstrapAdmin:Password"];
    if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(password))
    {
        throw new InvalidOperationException("BootstrapAdmin username, full name, and password must be supplied through secure configuration.");
    }

    var identityService = scope.ServiceProvider.GetRequiredService<IIdentityService>();
    await identityService.CreateUserAsync(
        new CreateUserRequest(username, fullName, password, RoleNames.Admin),
        Guid.Empty,
        CancellationToken.None);
    Console.WriteLine("Initial MediFlow administrator created successfully.");
    return;
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/api/health");
app.MapFallbackToFile("index.html");

app.Run();

public partial class Program;
