using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using MediFlow.Application.Backups;
using MediFlow.Domain.Auditing;
using MediFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace MediFlow.Infrastructure.Backups;

public sealed class PostgresBackupService(
    MediFlowDbContext dbContext,
    BackupOptions options,
    TimeProvider timeProvider) : IBackupService
{
    private static readonly SemaphoreSlim BackupLock = new(1, 1);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public async Task<IReadOnlyCollection<BackupSummary>> ListAsync(CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(options.DirectoryPath);
        var manifests = Directory.EnumerateFiles(options.DirectoryPath, "mediflow_*.json", SearchOption.TopDirectoryOnly)
            .Select(ReadManifest)
            .Where(item => item is not null)
            .Cast<BackupManifest>()
            .Where(item => File.Exists(BackupPath(item.Id)))
            .OrderByDescending(item => item.CreatedAtUtc)
            .Select(ToSummary)
            .ToArray();
        return await Task.FromResult(manifests);
    }

    public async Task<BackupSummary> CreateAsync(CreateBackupRequest request, Guid? actorUserId, CancellationToken cancellationToken)
    {
        var reason = RequiredReason(request.Reason);
        await BackupLock.WaitAsync(cancellationToken);
        try
        {
            Directory.CreateDirectory(options.DirectoryPath);
            var now = timeProvider.GetUtcNow().UtcDateTime;
            var id = $"mediflow_{now:yyyyMMdd_HHmmss_fffZ}_{Guid.NewGuid():N}";
            var finalPath = BackupPath(id);
            var temporaryPath = finalPath + ".tmp";
            try
            {
                await RunPostgresToolAsync("pg_dump.exe", ["--format=custom", "--no-owner", "--no-privileges", $"--file={temporaryPath}"], cancellationToken);
                var size = new FileInfo(temporaryPath).Length;
                if (size == 0) throw new InvalidOperationException("PostgreSQL produced an empty backup file.");
                var sha256 = await ComputeSha256Async(temporaryPath, cancellationToken);
                File.Move(temporaryPath, finalPath);
                var manifest = new BackupManifest(id, Path.GetFileName(finalPath), size, sha256, now, null);
                await WriteManifestAsync(manifest, cancellationToken);
                dbContext.AuditEvents.Add(new AuditEvent(Guid.NewGuid(), actorUserId, "backup.created", "DatabaseBackup", id, reason, now));
                await dbContext.SaveChangesAsync(cancellationToken);
                return ToSummary(manifest);
            }
            finally
            {
                if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
            }
        }
        finally
        {
            BackupLock.Release();
        }
    }

    public async Task<BackupSummary> VerifyAsync(string backupId, VerifyBackupRequest request, Guid? actorUserId, CancellationToken cancellationToken)
    {
        var reason = RequiredReason(request.Reason);
        var manifest = RequiredManifest(backupId);
        var path = BackupPath(manifest.Id);
        if (!File.Exists(path)) throw new FileNotFoundException("The backup file is missing.");
        var actualHash = await ComputeSha256Async(path, cancellationToken);
        if (!CryptographicOperations.FixedTimeEquals(Convert.FromHexString(actualHash), Convert.FromHexString(manifest.Sha256)))
            throw new InvalidDataException("The backup checksum does not match. Do not restore this file.");
        await RunPostgresToolAsync("pg_restore.exe", ["--list", path], cancellationToken, includeConnection: false);
        var verifiedAt = timeProvider.GetUtcNow().UtcDateTime;
        manifest = manifest with { LastVerifiedAtUtc = verifiedAt };
        await WriteManifestAsync(manifest, cancellationToken);
        dbContext.AuditEvents.Add(new AuditEvent(Guid.NewGuid(), actorUserId, "backup.verified", "DatabaseBackup", backupId, reason, verifiedAt));
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToSummary(manifest);
    }

    public Task<BackupDownload> GetDownloadAsync(string backupId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var manifest = RequiredManifest(backupId);
        var path = BackupPath(manifest.Id);
        if (!File.Exists(path)) throw new FileNotFoundException("The backup file is missing.");
        return Task.FromResult(new BackupDownload(manifest.FileName, path));
    }

    private async Task RunPostgresToolAsync(string executableName, IReadOnlyCollection<string> arguments, CancellationToken cancellationToken, bool includeConnection = true)
    {
        var executablePath = ResolveTool(executableName);
        var builder = new NpgsqlConnectionStringBuilder(options.ConnectionString);
        var startInfo = new ProcessStartInfo(executablePath) { RedirectStandardError = true, RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true };
        foreach (var argument in arguments) startInfo.ArgumentList.Add(argument);
        if (includeConnection)
        {
            var host = builder.Host ?? throw new InvalidOperationException("The database host is not configured.");
            var username = builder.Username ?? throw new InvalidOperationException("The database username is not configured.");
            var database = builder.Database ?? throw new InvalidOperationException("The database name is not configured.");
            startInfo.ArgumentList.Add("--host"); startInfo.ArgumentList.Add(host);
            startInfo.ArgumentList.Add("--port"); startInfo.ArgumentList.Add(builder.Port.ToString(System.Globalization.CultureInfo.InvariantCulture));
            startInfo.ArgumentList.Add("--username"); startInfo.ArgumentList.Add(username);
            startInfo.ArgumentList.Add("--dbname"); startInfo.ArgumentList.Add(database);
            if (!string.IsNullOrEmpty(builder.Password)) startInfo.Environment["PGPASSWORD"] = builder.Password;
        }
        using var process = Process.Start(startInfo) ?? throw new InvalidOperationException($"Could not start {executableName}.");
        var errorTask = process.StandardError.ReadToEndAsync(cancellationToken);
        var outputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
        try { await process.WaitForExitAsync(cancellationToken); }
        catch (OperationCanceledException)
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync(CancellationToken.None);
            throw;
        }
        var error = await errorTask;
        await outputTask;
        if (process.ExitCode != 0) throw new InvalidOperationException($"PostgreSQL backup tool failed: {Sanitize(error)}");
    }

    private string ResolveTool(string executableName)
    {
        if (!string.IsNullOrWhiteSpace(options.PostgreSqlBinPath))
        {
            var configured = Path.Combine(options.PostgreSqlBinPath, executableName);
            if (File.Exists(configured)) return configured;
        }
        var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        var root = Path.Combine(programFiles, "PostgreSQL");
        if (Directory.Exists(root))
        {
            var found = Directory.EnumerateFiles(root, executableName, SearchOption.AllDirectories)
                .OrderBy(path => path.Contains("pgAdmin", StringComparison.OrdinalIgnoreCase))
                .FirstOrDefault();
            if (found is not null) return found;
        }
        throw new InvalidOperationException($"{executableName} was not found. Configure Backup:PostgreSqlBinPath.");
    }

    private BackupManifest RequiredManifest(string backupId)
    {
        if (string.IsNullOrWhiteSpace(backupId) || backupId.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || !backupId.StartsWith("mediflow_", StringComparison.Ordinal))
            throw new ArgumentException("The backup identifier is invalid.");
        return ReadManifest(ManifestPath(backupId)) ?? throw new KeyNotFoundException("Backup not found.");
    }

    private static string RequiredReason(string? reason)
    {
        var value = reason?.Trim();
        if (string.IsNullOrWhiteSpace(value) || value.Length < 5) throw new ArgumentException("A reason of at least 5 characters is required.");
        if (value.Length > 500) throw new ArgumentException("The reason cannot exceed 500 characters.");
        return value;
    }

    private static string Sanitize(string value) => string.IsNullOrWhiteSpace(value) ? "No details were returned." : value.Trim().ReplaceLineEndings(" ");
    private string BackupPath(string id) => Path.Combine(options.DirectoryPath, id + ".dump");
    private string ManifestPath(string id) => Path.Combine(options.DirectoryPath, id + ".json");
    private BackupManifest? ReadManifest(string path)
    {
        try { return JsonSerializer.Deserialize<BackupManifest>(File.ReadAllText(path), JsonOptions); }
        catch (JsonException) { return null; }
        catch (IOException) { return null; }
    }
    private async Task WriteManifestAsync(BackupManifest manifest, CancellationToken cancellationToken) =>
        await File.WriteAllTextAsync(ManifestPath(manifest.Id), JsonSerializer.Serialize(manifest, JsonOptions), cancellationToken);
    private static async Task<string> ComputeSha256Async(string path, CancellationToken cancellationToken)
    {
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, FileOptions.Asynchronous | FileOptions.SequentialScan);
        return Convert.ToHexString(await SHA256.HashDataAsync(stream, cancellationToken)).ToLowerInvariant();
    }
    private static BackupSummary ToSummary(BackupManifest item) => new(item.Id, item.FileName, item.SizeBytes, item.Sha256, item.CreatedAtUtc, item.LastVerifiedAtUtc, item.LastVerifiedAtUtc.HasValue);

    private sealed record BackupManifest(string Id, string FileName, long SizeBytes, string Sha256, DateTime CreatedAtUtc, DateTime? LastVerifiedAtUtc);
}
