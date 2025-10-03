using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Dapper;
using Npgsql;
using Unjai.Contracts.Messaging;
using Unjai.Domain.Dtos;

namespace Unjai.WorkerService.Outbox;

internal sealed class OutboxProcessor
{
    private static readonly ConcurrentDictionary<string, Type> _typeCache = new();

    private readonly ILogger<OutboxProcessor> _logger;
    private readonly NpgsqlDataSource _dataSource;
    private readonly IMessagePublisher _messagePublisher;

    private readonly int _batchSize;

    public OutboxProcessor(ILogger<OutboxProcessor> logger,
        IConfiguration configuration,
        NpgsqlDataSource dataSource,
        IMessagePublisher messagePublisher)
    {
        _logger = logger;

        _batchSize = configuration.GetSection("OutboxMessage").GetValue<int>("ReadDbBatchSize");

        _dataSource = dataSource;
        _messagePublisher = messagePublisher;
    }

    public async Task<int> Execute(CancellationToken stoppingToken = default)
    {
        var totalStopwatch = Stopwatch.StartNew();
        var stepStopwatch = new Stopwatch();

        await using var connection = await _dataSource.OpenConnectionAsync(stoppingToken);
        await using var transaction = await connection.BeginTransactionAsync(stoppingToken);

        // 1. Claim batch of messages
        stepStopwatch.Restart();
        var outboxMessages = (await connection.QueryAsync<OutboxMessageDto>(
            """
            SELECT id AS Id, type AS Type, content AS Content
            FROM outbox_messages
            WHERE processed_on_utc IS NULL
            ORDER BY occurred_on_utc
            LIMIT @BatchSize
            FOR UPDATE SKIP LOCKED;
            """,
            new { BatchSize = _batchSize },
            transaction: transaction)).ToList();
        var queryTime = stepStopwatch.ElapsedMilliseconds;

        if (outboxMessages.Count == 0)
        {
            await transaction.CommitAsync(stoppingToken);
            return 0;
        }

        // 2. Publish in parallel
        var updateQueue = new ConcurrentQueue<OutboxUpdate>();
        stepStopwatch.Restart();
        var parallelOptions = new ParallelOptions
        {
            MaxDegreeOfParallelism = 8, // config
            CancellationToken = stoppingToken
        };
        await Parallel.ForEachAsync(
            outboxMessages,              // IEnumerable<OutboxMessageDto>
            parallelOptions,             // ParallelOptions
            async (message, token) =>    // lambda
            {
                await PublishMessage(message, updateQueue, _messagePublisher, token);
            });
        var publishTime = stepStopwatch.ElapsedMilliseconds;

        // 3. Bulk update with COPY + UPDATE
        stepStopwatch.Restart();
        if (!updateQueue.IsEmpty)
        {
            await BulkUpdate(connection, transaction, updateQueue.ToList(), stoppingToken);
        }
        var updateTime = stepStopwatch.ElapsedMilliseconds;

        await transaction.CommitAsync(stoppingToken);

        totalStopwatch.Stop();
        var totalTime = totalStopwatch.ElapsedMilliseconds;

        _logger.LogInformation(
            "Outbox processing completed. Total time: {TotalTime}ms, Query time: {QueryTime}, Publish time: {PublishTime}, Update time: {UpdateTime}, Messages processed: {MessagesProcessed}",
            totalTime, queryTime, publishTime, updateTime, outboxMessages.Count);

        return outboxMessages.Count;
    }

    private static async Task BulkUpdate(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        List<OutboxUpdate> updates,
        CancellationToken token)
    {
        // Create temp table for updates
        await connection.ExecuteAsync(
            "CREATE TEMP TABLE tmp_updates (id uuid, processed_on_utc timestamptz, error text) ON COMMIT DROP;",
            transaction: transaction);

        await using (var writer = await connection.BeginBinaryImportAsync(
            "COPY tmp_updates (id, processed_on_utc, error) FROM STDIN (FORMAT BINARY)", token))
        {
            foreach (var u in updates)
            {
                await writer.StartRowAsync(token);
                await writer.WriteAsync(u.Id, NpgsqlTypes.NpgsqlDbType.Uuid, token);
                await writer.WriteAsync(u.ProcessedOnUtc, NpgsqlTypes.NpgsqlDbType.TimestampTz, token);
                await writer.WriteAsync(u.Error, NpgsqlTypes.NpgsqlDbType.Text, token);
            }

            await writer.CompleteAsync(token);
        }

        // Apply updates in a single statement
        await connection.ExecuteAsync(
            """
            UPDATE outbox_messages o
            SET processed_on_utc = t.processed_on_utc,
                error = t.error
            FROM tmp_updates t
            WHERE o.id = t.id;
            """,
            transaction: transaction);
    }

    private static async Task PublishMessage(
        OutboxMessageDto outboxMessage,
        ConcurrentQueue<OutboxUpdate> updateQueue,
        IMessagePublisher messagePublisher,
        CancellationToken stoppingToken
        )
    {
        try
        {
            var messageType = GetOrAddMessageType(outboxMessage.Type);
            var deserializedMessage = JsonSerializer.Deserialize(outboxMessage.Content, messageType)!;

            await messagePublisher.PublishAsync(outboxMessage.Type, deserializedMessage, stoppingToken);

            updateQueue.Enqueue(new OutboxUpdate
            {
                Id = outboxMessage.Id,
                ProcessedOnUtc = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            updateQueue.Enqueue(new OutboxUpdate
            {
                Id = outboxMessage.Id,
                ProcessedOnUtc = DateTime.UtcNow,
                Error = ex.ToString()
            });
        }
    }

    private static Type GetOrAddMessageType(string typeName)
    {
        return _typeCache.GetOrAdd(
            typeName,
            name => Unjai.Contracts.AssemblyReference.Assembly.GetType(name)!);
    }

    private struct OutboxUpdate
    {
        public Guid Id { get; init; }
        public DateTime ProcessedOnUtc { get; init; }
        public string? Error { get; init; }
    }
}
