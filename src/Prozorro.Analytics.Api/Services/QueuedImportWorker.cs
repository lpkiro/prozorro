namespace Prozorro.Analytics.Api.Services;

public sealed class QueuedImportWorker(
    ImportQueue queue,
    IServiceScopeFactory scopeFactory,
    ILogger<QueuedImportWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var item in queue.ReadAllAsync(stoppingToken))
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var importer = scope.ServiceProvider.GetRequiredService<ProzorroImportService>();
                await importer.RunExistingAsync(item.ImportRunId, item.MaxPages, item.MaxDetails, item.Offset, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Queued import {ImportRunId} failed outside import service handling", item.ImportRunId);
            }
        }
    }
}
