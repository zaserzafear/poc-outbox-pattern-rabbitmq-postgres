namespace Unjai.WorkerService.Outbox;

public sealed class OutboxBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly ILogger<OutboxBackgroundService> _logger;
    private readonly int _maxParallelism;
    private int _totalIterations;
    private int _totalProcessedMessages;

    public OutboxBackgroundService(
        ILogger<OutboxBackgroundService> logger,
        IServiceScopeFactory serviceScopeFactory,
        IConfiguration configuration)
    {
        _logger = logger;
        _serviceScopeFactory = serviceScopeFactory;
        _maxParallelism = configuration.GetSection("OutboxMessage").GetValue<int>("MaxParallelism", 4);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        //using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(1));
        //using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cts.Token, stoppingToken);

        _logger.LogInformation("OutboxBackgroundService started with parallelism {Parallelism}", _maxParallelism);

        var parallelOptions = new ParallelOptions
        {
            MaxDegreeOfParallelism = _maxParallelism,
            CancellationToken = stoppingToken,
        };

        try
        {
            await Parallel.ForEachAsync(
                Enumerable.Range(0, _maxParallelism),
                parallelOptions,
                async (_, token) => await ProcessLoopAsync(token));
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("OutboxBackgroundService is shutting down...");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fatal error in OutboxBackgroundService");
        }
    }

    private async Task ProcessLoopAsync(CancellationToken stoppingToken)
    {
        using var scope = _serviceScopeFactory.CreateScope();
        var outboxProcessor = scope.ServiceProvider.GetRequiredService<OutboxProcessor>();

        while (!stoppingToken.IsCancellationRequested)
        {
            var iteration = Interlocked.Increment(ref _totalIterations);
            try
            {
                int processed = await outboxProcessor.ExecuteAsync(stoppingToken);
                var total = Interlocked.Add(ref _totalProcessedMessages, processed);

                if (processed == 0)
                {
                    _logger.LogInformation(
                        "Iteration {Iteration} on thread {ThreadId}: No messages to process, waiting 5 seconds...",
                        iteration, Environment.CurrentManagedThreadId);

                    await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                }
                else
                {
                    _logger.LogInformation(
                        "Iteration {Iteration} done on thread {ThreadId}: Processed {Processed}, Total processed: {Total}",
                        iteration, Environment.CurrentManagedThreadId, processed, total);
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error at iteration {Iteration}", iteration);
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }
}
