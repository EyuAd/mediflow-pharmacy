using MediFlow.Application.Backups;

namespace MediFlow.Api.Backups;

public sealed record BackupScheduleStatus(bool Enabled, int HourInEthiopia, DateTime? LastSuccessUtc,
    DateTime? NextAttemptUtc, string? Error, bool Running);

public sealed class BackupScheduleState(IConfiguration configuration)
{
    public BackupScheduleStatus Current { get; set; } = new(
        configuration.GetValue("Backup:ScheduleEnabled", false),
        Math.Clamp(configuration.GetValue("Backup:DailyHourEthiopia", 20), 0, 23), null, null, null, false);
}

public sealed class ScheduledBackupWorker(IServiceScopeFactory scopes, BackupScheduleState state,
    TimeProvider clock, ILogger<ScheduledBackupWorker> logger) : BackgroundService
{
    private static readonly Action<ILogger, Exception?> LogFailure = LoggerMessage.Define(LogLevel.Error,
        new EventId(1001, "ScheduledBackupFailed"), "Scheduled database backup failed. Check backup storage, permissions and PostgreSQL tools.");
    public static DateTime LatestDueUtc(DateTime utcNow, int hourInEthiopia)
    {
        var local = utcNow.AddHours(3);
        var due = local.Date.AddHours(hourInEthiopia);
        if (local < due) due = due.AddDays(-1);
        return DateTime.SpecifyKind(due.AddHours(-3), DateTimeKind.Utc);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!state.Current.Enabled) return;
        // Let web startup complete before potentially creating the first backup.
        await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
        while (!stoppingToken.IsCancellationRequested)
        {
            await CheckAsync(stoppingToken);
            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        }
    }

    public async Task CheckAsync(CancellationToken stoppingToken)
    {
        if (!state.Current.Enabled) return;
        var now = clock.GetUtcNow().UtcDateTime;
        if (state.Current.NextAttemptUtc is null || now >= state.Current.NextAttemptUtc)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var service = scope.ServiceProvider.GetRequiredService<IBackupService>();
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                timeout.CancelAfter(TimeSpan.FromMinutes(10));
                var last = (await service.ListAsync(timeout.Token)).Where(b => b.IntegrityVerified)
                    .OrderByDescending(b => b.CreatedAtUtc).FirstOrDefault();
                var due = LatestDueUtc(now, state.Current.HourInEthiopia);
                if (last is null || last.CreatedAtUtc < due)
                {
                    state.Current = state.Current with { Running = true };
                    var created = await service.CreateAsync(new("Automatic daily backup"), null, timeout.Token);
                    last = await service.VerifyAsync(created.Id, new("Automatic daily integrity verification"), null, timeout.Token);
                }
                state.Current = state.Current with
                {
                    LastSuccessUtc = last.CreatedAtUtc,
                    NextAttemptUtc = due.AddDays(1),
                    Error = null,
                    Running = false
                };
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
            catch (Exception)
            {
                // Do not publish PostgreSQL errors that could include local connection details.
                LogFailure(logger, null);
                state.Current = state.Current with
                {
                    Error = "Daily backup failed. Check server storage and PostgreSQL backup tools. Retrying in 15 minutes.",
                    NextAttemptUtc = clock.GetUtcNow().UtcDateTime.AddMinutes(15),
                    Running = false
                };
            }
        }
    }
}
