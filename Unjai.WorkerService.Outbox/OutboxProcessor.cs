using System.Collections.Concurrent;
using System.Text.Json;
using Dapper;
using Npgsql;
using Unjai.Domain.Dtos;

namespace Unjai.WorkerService.Outbox;

internal sealed class OutboxProcessor
{
    private static readonly ConcurrentDictionary<string, Type> _typeCache = new();

    private readonly ILogger<OutboxProcessor> _logger;
    private readonly string _connectionString;
    private readonly int _batchSize;

    public OutboxProcessor(ILogger<OutboxProcessor> logger,
        IConfiguration configuration)
    {
        _logger = logger;

        _connectionString = configuration.GetConnectionString("UnjaiDb")
            ?? throw new InvalidOperationException("Missing connection string: UnjaiDb");

        _batchSize = configuration.GetSection("OutboxMessage").GetValue<int>("ReadDbBatchSize");
        if (_batchSize <= 0)
        {
            _batchSize = 50;
        }
    }

    public async Task<int> Execute(CancellationToken stoppingToken = default)
    {
        _logger.LogInformation("OutboxBackgroundService started with batch size {BatchSize}", _batchSize);

        await using var connection = new NpgsqlConnection(_connectionString);
        await using var transaction = await connection.BeginTransactionAsync(stoppingToken);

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

        foreach (var outboxMessage in outboxMessages)
        {
            try
            {
                var messageType = GetOrAddMessageType(outboxMessage.Type);
                var deserializedMessage = JsonSerializer.Deserialize(outboxMessage.Content, messageType);

                // publish

                await connection.ExecuteAsync(
                    """
                    UPDATE outbox_messages
                    SET processed_on_utc = @ProcessedOnUtc
                    WHERE id = @Id
                    """,
                    new { ProcessedOnUtc = DateTime.UtcNow, outboxMessage.Id },
                    transaction: transaction);
            }
            catch (Exception ex)
            {
                await connection.ExecuteAsync(
                    """
                    UPDATE outbox_messages
                    SET processed_on_utc = @ProcessedOnUtc, error = @Error
                    WHERE id = @Id
                    """,
                    new { ProcessedOnUtc = DateTime.UtcNow, Error = ex.ToString(), outboxMessage.Id },
                    transaction: transaction);
            }
        }

        await transaction.CommitAsync(stoppingToken);

        return outboxMessages.Count;
    }

    private static Type GetOrAddMessageType(string typeName)
    {
        return _typeCache.GetOrAdd(
            typeName,
            name => Unjai.Contracts.AssemblyReference.Assembly.GetType(name)
                ?? throw new InvalidOperationException($"Type {name} not found in Contracts assembly"));
    }
}
