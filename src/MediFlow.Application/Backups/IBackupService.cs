namespace MediFlow.Application.Backups;

public interface IBackupService
{
    Task<IReadOnlyCollection<BackupSummary>> ListAsync(CancellationToken cancellationToken);
    Task<BackupSummary> CreateAsync(CreateBackupRequest request, Guid? actorUserId, CancellationToken cancellationToken);
    Task<BackupSummary> VerifyAsync(string backupId, VerifyBackupRequest request, Guid? actorUserId, CancellationToken cancellationToken);
    Task<BackupDownload> GetDownloadAsync(string backupId, CancellationToken cancellationToken);
}
