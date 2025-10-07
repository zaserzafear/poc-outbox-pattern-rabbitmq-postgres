using System.Collections.Concurrent;
using System.Data;
using System.Diagnostics;
using System.Globalization;
using Dapper;
using Npgsql;
using Unjai.Domain.Dtos;
using Unjai.Domain.Interfaces.Messaging;

namespace Unjai.WorkerService.Outbox;

internal sealed class OutboxProcessor
{
    private readonly ILogger<OutboxProcessor> _logger;
    private readonly NpgsqlDataSource _dataSource;
    private readonly IMessagePublisher _messagePublisher;

    private readonly int _readDbBatchSize;

    public OutboxProcessor(
        ILogger<OutboxProcessor> logger,
        IConfiguration configuration,
        NpgsqlDataSource dataSource,
        IMessagePublisher messagePublisher)
    {
        _logger = logger;
        _dataSource = dataSource;
        _messagePublisher = messagePublisher;

        _readDbBatchSize = configuration.GetValue<int>("OutboxMessage:ReadDbBatchSize", 1000);
    }

    public async Task<int> ExecuteAsync(CancellationToken stoppingToken = default)
    {
        var totalStopwatch = Stopwatch.StartNew();
        var stepStopwatch = new Stopwatch();

        await using var connection = await _dataSource.OpenConnectionAsync(stoppingToken);
        await using var transaction = await connection.BeginTransactionAsync(stoppingToken);

        stepStopwatch.Restart();

        // Step 1. Claim batch of messages
        var outboxMessages = (await connection.QueryAsync<OutboxMessageDto>(
            """
            SELECT id AS Id, type AS Type, content AS Content
            FROM outbox_messages
            WHERE processed_on_utc IS NULL
            ORDER BY occurred_on_utc
            LIMIT @BatchSize
            FOR UPDATE SKIP LOCKED;
            """,
            new { BatchSize = _readDbBatchSize },
            transaction: transaction)).ToList();

        var queryTime = stepStopwatch.ElapsedMilliseconds;

        if (outboxMessages.Count == 0)
        {
            _logger.LogInformation(
                "Outbox batch done No found. Query time: {QueryTime}ms | Total elapsed: {TotalTime}ms",
                queryTime,
                totalStopwatch.ElapsedMilliseconds);
            return 0;
        }

        // Step 2. publish batches to messaging and store updateQueue
        var updateQueue = new ConcurrentQueue<OutboxUpdate>();
        stepStopwatch.Restart();

        var publishTasks = new List<Task>();

        foreach (var outboxMessage in outboxMessages)
        {
            publishTasks.Add(PublishAndTrackAsync(outboxMessage, updateQueue, stoppingToken));
        }

        await Task.WhenAll(publishTasks);

        // Flush Kafka producer once at the end
        await _messagePublisher.FlushAsync(stoppingToken);

        var publishTime = stepStopwatch.ElapsedMilliseconds;

        // Local function to wrap publish + tracking
        async Task PublishAndTrackAsync(OutboxMessageDto msg, ConcurrentQueue<OutboxUpdate> updates, CancellationToken ct)
        {
            try
            {
                await _messagePublisher.PublishAsync(msg, ct);
                updates.Enqueue(new OutboxUpdate
                {
                    Id = msg.Id,
                    ProcessedOnUtc = DateTime.UtcNow
                });
            }
            catch (Exception ex)
            {
                updates.Enqueue(new OutboxUpdate
                {
                    Id = msg.Id,
                    ProcessedOnUtc = DateTime.UtcNow,
                    Error = ex.ToString()
                });

                _logger.LogError(ex, "Failed to publish message {MessageId}", msg.Id);
            }
        }

        // Step 3. Bulk update processed messages
        stepStopwatch.Restart();
        if (!updateQueue.IsEmpty)
        {
            await BulkUpdate(connection, transaction, updateQueue, stoppingToken);
        }

        var updateTime = stepStopwatch.ElapsedMilliseconds;

        await transaction.CommitAsync(stoppingToken);
        totalStopwatch.Stop();

        _logger.LogInformation(
            "Outbox batch done: {Count} messages | Query: {QueryTime}ms | Publish: {PublishTime}ms | Update: {UpdateTime}ms | Total: {TotalTime}ms",
            outboxMessages.Count, queryTime, publishTime, updateTime, totalStopwatch.ElapsedMilliseconds);

        return outboxMessages.Count;
    }

    private static async Task BulkUpdate(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        ConcurrentQueue<OutboxUpdate> updateQueue,
        CancellationToken token)
    {
        var updateSql = """
            UPDATE outbox_messages
            SET processed_on_utc = v.processed_on_utc,
                error = v.error
            FROM (VALUES
                {0}
            ) AS v(id, processed_on_utc, error)
            WHERE outbox_messages.id = v.id::uuid
            """;

        var updates = updateQueue.ToList();
        var valuesList = string.Join(",",
            updateQueue.Select((_, i) => $"(@Id{i}, @ProcessedOn{i}, @Error{i})"));

        var parameters = new DynamicParameters();
        for (int i = 0; i < updateQueue.Count; i++)
        {
            parameters.Add($"Id{i}", updates[i].Id.ToString());
            parameters.Add($"ProcessedOn{i}", updates[i].ProcessedOnUtc);
            parameters.Add($"Error{i}", updates[i].Error);
        }

        var formattedSql = string.Format(
            CultureInfo.InvariantCulture,
            updateSql,
            valuesList);

        await connection.ExecuteAsync(
            formattedSql,
            parameters,
            transaction: transaction);
    }

    private struct OutboxUpdate
    {
        public Guid Id { get; init; }
        public DateTime ProcessedOnUtc { get; init; }
        public string? Error { get; init; }
    }
}
