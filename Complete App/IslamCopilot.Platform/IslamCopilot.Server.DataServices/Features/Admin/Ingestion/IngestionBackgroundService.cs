using System.Threading.Channels;
using IslamCopilot.AI.Ingestion;
using IslamCopilot.AI.Models.Enums;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace IslamCopilot.Server.DataServices.Features.Admin.Ingestion;

/// <summary>A single ingestion trigger request, queued by the HTTP endpoint.</summary>
public record IngestionJob(List<EmbeddingSourceType>? SourceTypes, bool CleanupChainReferences);

/// <summary>
/// Singleton hand-off between the scoped HTTP endpoint and the hosted worker.
/// Unbounded channel: ingestion triggers are rare admin actions.
/// </summary>
public class IngestionJobQueue
{
    private readonly Channel<IngestionJob> _channel = Channel.CreateUnbounded<IngestionJob>();

    public void Enqueue(IngestionJob job) => _channel.Writer.TryWrite(job);

    public ChannelReader<IngestionJob> Reader => _channel.Reader;
}

/// <summary>
/// BackgroundService that consumes IngestionJobs. Each job runs in its own DI scope
/// (IIngestionService depends on scoped services / DbContext), serialized with a
/// semaphore so concurrent triggers queue up instead of overlapping.
/// </summary>
public class IngestionBackgroundService : BackgroundService
{
    private static readonly SemaphoreSlim Gate = new(1, 1);

    private readonly IngestionJobQueue _queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<IngestionBackgroundService> _logger;

    public IngestionBackgroundService(
        IngestionJobQueue queue,
        IServiceScopeFactory scopeFactory,
        ILogger<IngestionBackgroundService> logger)
    {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (await _queue.Reader.WaitToReadAsync(stoppingToken))
        {
            while (_queue.Reader.TryRead(out var job))
            {
                await Gate.WaitAsync(stoppingToken);
                try
                {
                    await using var scope = _scopeFactory.CreateAsyncScope();
                    var ingestion = scope.ServiceProvider.GetRequiredService<IIngestionService>();

                    if (job.CleanupChainReferences)
                        await ingestion.CleanupChainReferenceEmbeddingsAsync(stoppingToken);

                    await ingestion.RunAsync(job.SourceTypes, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Background ingestion job failed");
                }
                finally
                {
                    Gate.Release();
                }
            }
        }
    }
}
