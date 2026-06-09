using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace InfinityElectronics.ERP.Sync;

public sealed class SyncWorkerOptions
{
    /// <summary>How often to pull from ERP. Default: 15 minutes.</summary>
    public TimeSpan Interval { get; init; } = TimeSpan.FromMinutes(15);
}

/// <summary>
/// Long-running background service that triggers <see cref="ProductSyncService"/>
/// on a fixed interval. Runs once immediately on startup, then waits.
/// A failed sync is swallowed and retried at the next tick.
/// </summary>
public sealed class SyncWorker(
    IServiceScopeFactory scopeFactory,
    IOptions<SyncWorkerOptions> options,
    ILogger<SyncWorker> logger) : BackgroundService
{
    private readonly TimeSpan _interval = options.Value.Interval;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("SyncWorker started — interval: {Interval}", _interval);

        while (!stoppingToken.IsCancellationRequested)
        {
            await RunOnceAsync(stoppingToken);
            await Task.Delay(_interval, stoppingToken);
        }
    }

    private async Task RunOnceAsync(CancellationToken ct)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var svc = scope.ServiceProvider.GetRequiredService<ProductSyncService>();
            await svc.RunAsync(ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Sync failed — will retry in {Interval}", _interval);
        }
    }
}
