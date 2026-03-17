using Modi.Api.Services;

namespace Modi.Api.Workers;

internal sealed class IngestionWorker(
    IIngestionJobQueue ingestionJobQueue,
    IServiceScopeFactory serviceScopeFactory,
    ILogger<IngestionWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var jobId = await ingestionJobQueue.DequeueAsync(stoppingToken);
                await using var scope = serviceScopeFactory.CreateAsyncScope();
                var processor = scope.ServiceProvider.GetRequiredService<IIngestionJobProcessor>();
                await processor.ProcessAsync(jobId, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Unhandled exception in the ingestion background worker.");
            }
        }
    }
}
