namespace Unjai.WorkerService.Outbox;

public sealed class OutboxBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly ILogger<OutboxBackgroundService> _logger;

    //private readonly int _outboxProcessorFrequency;
    private readonly int _maxParallelism;
    private int _totalIterations;
    private int _totalProcessedMessage;

    public OutboxBackgroundService(ILogger<OutboxBackgroundService> logger,
        IServiceScopeFactory serviceScopeFactory,
        IConfiguration configuration)
    {
        _logger = logger;
        _serviceScopeFactory = serviceScopeFactory;

        //_outboxProcessorFrequency = 5;

        _maxParallelism = configuration.GetSection("OutboxMessage").GetValue<int>("MaxParallelism");
        _totalIterations = 6;
        _totalProcessedMessage = 0;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(1));
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cts.Token, stoppingToken);

        var parallelOptions = new ParallelOptions
        {
            MaxDegreeOfParallelism = _maxParallelism,
            CancellationToken = linkedCts.Token,
        };

        try
        {
            await Parallel.ForEachAsync(
                Enumerable.Range(0, _maxParallelism),
                parallelOptions,
                async (_, token) =>
                {
                    await ProcessOutboxMessages(token);
                });
        }
        catch (OperationCanceledException)
        {
            _logger.LogError("OutboxBackgroundService cancelled.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred in OutboxBackgroundService");
        }
        finally
        {
            _logger.LogInformation("OutboxBackgroundService finished...");
        }
    }

    public async Task ProcessOutboxMessages(CancellationToken stoppingToken)
    {
        using var scope = _serviceScopeFactory.CreateScope();
        var outboxProcessor = scope.ServiceProvider.GetRequiredService<OutboxProcessor>();

        while (!stoppingToken.IsCancellationRequested)
        {
            var iterationCount = Interlocked.Increment(ref _totalIterations);
            _logger.LogInformation("Starting iteration {Iteration}", iterationCount);

            try
            {
                int processedMessages = await outboxProcessor.Execute(stoppingToken);
                var totalProcessedMessages = Interlocked.Add(ref _totalProcessedMessage, processedMessages);

                _logger.LogInformation(
                    "Iteration {Iteration} completed. Processed {ProcessedMessages}. Total processed: {TotalProcessedMessages}",
                    iterationCount, processedMessages, totalProcessedMessages
                );
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                _logger.LogError("Processing cancelled at iteration {Iteration}", iterationCount);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while processing outbox messages at iteration {Iteration}", iterationCount);

                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }

            //await Task.Delay(TimeSpan.FromSeconds(_outboxProcessorFrequency), stoppingToken);
        }
    }

}
