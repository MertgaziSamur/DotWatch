using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DotWatch.Storage.Relational;

internal sealed class RetentionCleanupService : BackgroundService
{
    private readonly RelationalStorageProvider _storage;
    private readonly RelationalStorageOptions _options;
    private readonly ILogger<RetentionCleanupService> _logger;

    public RetentionCleanupService(
        RelationalStorageProvider storage,
        RelationalStorageOptions options,
        ILogger<RetentionCleanupService> logger)
    {
        _storage = storage;
        _options = options;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
                await _storage.CleanupOldDataAsync(stoppingToken);
                _logger.LogInformation("DotWatch retention cleanup completed. Retention: {Days} days", _options.RetentionDays);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during DotWatch retention cleanup");
            }
        }
    }
}
