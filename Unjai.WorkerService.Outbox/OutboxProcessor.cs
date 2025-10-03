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
        if (_batchSize <= 0)
        {
            _batchSize = 50;
        }

        _dataSource = dataSource;
        _messagePublisher = messagePublisher;
    }

    public async Task<int> Execute(CancellationToken stoppingToken = default)
    {
        var totalStopwatch = Stopwatch.StartNew();
        var stepStopwatch = new Stopwatch();

        await using var connection = await _dataSource.OpenConnectionAsync(stoppingToken);
        await using var transaction = await connection.BeginTransactionAsync(stoppingToken);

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
            transaction: transaction)).AsList();
        var queryTime = stepStopwatch.ElapsedMilliseconds;

        var updateQueue = new ConcurrentQueue<OutboxUpdate>();

        stepStopwatch.Restart();
        var publishTask = outboxMessages
            .Select(message => PublishMessage(message, updateQueue, _messagePublisher, stoppingToken));
        await Task.WhenAll(publishTask);
        var publishTime = stepStopwatch.ElapsedMilliseconds;

        stepStopwatch.Restart();
        if (!updateQueue.IsEmpty)
        {
            var updateSql =
                """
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

            await connection.ExecuteAsync(formattedSql, parameters, transaction: transaction);
        }
        var updateTime = stepStopwatch.ElapsedMilliseconds;

        await transaction.CommitAsync(stoppingToken);

        totalStopwatch.Stop();
        var totalTime = totalStopwatch.ElapsedMilliseconds;

        var MessagesProcessed = outboxMessages.Count;

        _logger.LogInformation("Outbox processing completed. Total time: {TotalTime}ms, Query time: {QueryTime}, Publish time :{PublishTime}, Update time: {UpdateTime}, Messages processed: {MessagesProcessed}", totalTime, queryTime, publishTime, updateTime, MessagesProcessed);

        return MessagesProcessed;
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

            updateQueue.Enqueue(
                new OutboxUpdate { Id = outboxMessage.Id, ProcessedOnUtc = DateTime.Now });
        }
        catch (Exception ex)
        {
            updateQueue.Enqueue(
                new OutboxUpdate { Id = outboxMessage.Id, ProcessedOnUtc = DateTime.Now, Error = ex.ToString() });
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
