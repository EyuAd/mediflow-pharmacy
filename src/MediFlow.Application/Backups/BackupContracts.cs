namespace MediFlow.Application.Backups;

public sealed record CreateBackupRequest(string Reason);
public sealed record VerifyBackupRequest(string Reason);

public sealed record BackupSummary(
    string Id,
    string FileName,
    long SizeBytes,
    string Sha256,
    DateTime CreatedAtUtc,
    DateTime? LastVerifiedAtUtc,
    bool IntegrityVerified);

public sealed record BackupDownload(string FileName, string FilePath);
