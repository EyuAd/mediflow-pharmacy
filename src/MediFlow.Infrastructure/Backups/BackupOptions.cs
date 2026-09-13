namespace MediFlow.Infrastructure.Backups;

public sealed record BackupOptions(string ConnectionString, string DirectoryPath, string? PostgreSqlBinPath);
