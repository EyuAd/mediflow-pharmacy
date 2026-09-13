using MediFlow.Application.Backups;
using MediFlow.Infrastructure.Backups;
using MediFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MediFlow.Api.IntegrationTests;

public sealed class BackupServiceValidationTests : IDisposable
{
    private readonly MediFlowDbContext _dbContext;
    private readonly PostgresBackupService _service;

    public BackupServiceValidationTests()
    {
        var options = new DbContextOptionsBuilder<MediFlowDbContext>()
            .UseNpgsql("Host=localhost;Database=unused;Username=unused")
            .Options;
        _dbContext = new MediFlowDbContext(options);
        _service = new PostgresBackupService(_dbContext, new BackupOptions("Host=localhost;Database=unused;Username=unused", Path.GetTempPath(), null), TimeProvider.System);
    }

    [Theory]
    [InlineData("")]
    [InlineData("test")]
    public async Task CreateRequiresMeaningfulReason(string reason)
    {
        var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.CreateAsync(new CreateBackupRequest(reason), Guid.NewGuid(), CancellationToken.None));

        Assert.Contains("reason", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("../database")]
    [InlineData("other_backup")]
    public async Task DownloadRejectsInvalidIdentifier(string backupId)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _service.GetDownloadAsync(backupId, CancellationToken.None));
    }

    public void Dispose() => _dbContext.Dispose();
}
