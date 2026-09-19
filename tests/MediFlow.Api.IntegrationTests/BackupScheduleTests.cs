using MediFlow.Api.Backups;
using MediFlow.Application.Backups;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace MediFlow.Api.IntegrationTests;

public sealed class BackupScheduleTests
{
    [Fact]
    public async Task MissedBackupIsCreatedVerifiedAndNotRepeatedAfterRestart()
    {
        var fake = new FakeBackups();
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Backup:ScheduleEnabled"] = "true" }).Build();
        using var services = new ServiceCollection().AddSingleton<IBackupService>(fake).BuildServiceProvider();
        var state = new BackupScheduleState(config);
        using var worker = new ScheduledBackupWorker(services.GetRequiredService<IServiceScopeFactory>(), state, TimeProvider.System, NullLogger<ScheduledBackupWorker>.Instance);
        await worker.CheckAsync(CancellationToken.None);
        Assert.Equal(1, fake.Creates);
        Assert.NotNull(state.Current.LastSuccessUtc);
        Assert.Null(state.Current.Error);
        var restarted = new BackupScheduleState(config);
        using var second = new ScheduledBackupWorker(services.GetRequiredService<IServiceScopeFactory>(), restarted, TimeProvider.System, NullLogger<ScheduledBackupWorker>.Instance);
        await second.CheckAsync(CancellationToken.None);
        Assert.Equal(1, fake.Creates);
        Assert.NotNull(restarted.Current.LastSuccessUtc);
    }

    [Fact]
    public async Task BackupFailureIsVisibleAndRetriesAreDelayed()
    {
        var fake = new FakeBackups { Fail = true };
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Backup:ScheduleEnabled"] = "true" }).Build();
        using var services = new ServiceCollection().AddSingleton<IBackupService>(fake).BuildServiceProvider();
        var state = new BackupScheduleState(config);
        using var worker = new ScheduledBackupWorker(services.GetRequiredService<IServiceScopeFactory>(), state, TimeProvider.System, NullLogger<ScheduledBackupWorker>.Instance);
        await worker.CheckAsync(CancellationToken.None);
        Assert.NotNull(state.Current.Error);
        Assert.False(state.Current.Running);
        Assert.Null(state.Current.LastSuccessUtc);
        Assert.True(state.Current.NextAttemptUtc > DateTime.UtcNow.AddMinutes(14));
        await worker.CheckAsync(CancellationToken.None);
        Assert.Equal(1, fake.Creates);
    }

    private sealed class FakeBackups : IBackupService
    {
        public int Creates { get; private set; }
        public bool Fail { get; init; }
        private BackupSummary? _backup;
        public Task<IReadOnlyCollection<BackupSummary>> ListAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<BackupSummary>>(_backup is null ? [] : [_backup]);
        public Task<BackupSummary> CreateAsync(CreateBackupRequest request, Guid? actorUserId, CancellationToken cancellationToken)
        {
            Creates++;
            if (Fail) throw new IOException("Storage unavailable");
            Assert.Null(actorUserId);
            _backup = new("test", "test.dump", 100, "hash", DateTime.UtcNow, null, false);
            return Task.FromResult(_backup);
        }
        public Task<BackupSummary> VerifyAsync(string backupId, VerifyBackupRequest request, Guid? actorUserId, CancellationToken cancellationToken)
        {
            _backup = _backup! with { IntegrityVerified = true, LastVerifiedAtUtc = DateTime.UtcNow };
            return Task.FromResult(_backup);
        }
        public Task<BackupDownload> GetDownloadAsync(string backupId, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
    [Theory]
    [InlineData("2026-09-19T16:59:00Z", "2026-09-18T17:00:00Z")]
    [InlineData("2026-09-19T17:00:00Z", "2026-09-19T17:00:00Z")]
    [InlineData("2026-09-21T08:00:00Z", "2026-09-20T17:00:00Z")]
    public void DailyDeadlineUsesEthiopiaTimeAndCatchesUpAfterDowntime(string now, string due)
    {
        Assert.Equal(DateTime.Parse(due, System.Globalization.CultureInfo.InvariantCulture).ToUniversalTime(),
            ScheduledBackupWorker.LatestDueUtc(DateTime.Parse(now, System.Globalization.CultureInfo.InvariantCulture).ToUniversalTime(), 20));
    }
}
