namespace Prozorro.Analytics.Api.Services;

public sealed class ScheduledImportWorker(
    ImportQueue queue,
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<ScheduledImportWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var enabled = configuration.GetValue("ImportScheduler:Enabled", false);
        if (!enabled)
        {
            return;
        }

        var intervalMinutes = Math.Max(1, configuration.GetValue("ImportScheduler:IntervalMinutes", 60));
        var maxPages = Math.Clamp(configuration.GetValue("ImportScheduler:MaxPages", 1), 1, 100);
        var maxDetails = Math.Clamp(configuration.GetValue("ImportScheduler:MaxDetails", 50), 1, 5_000);

        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(intervalMinutes));

        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var runService = scope.ServiceProvider.GetRequiredService<ImportRunService>();
                var run = await runService.CreateQueuedRunAsync(stoppingToken);
                await queue.EnqueueAsync(new ImportQueueItem(run.Id, maxPages, maxDetails, null), stoppingToken);
                logger.LogInformation("Scheduled import {ImportRunId} queued", run.Id);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Scheduled import enqueue failed");
            }
        }
    }
}
