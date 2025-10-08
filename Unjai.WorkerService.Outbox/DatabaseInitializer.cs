using System.Text.Json;
using Npgsql;

namespace Unjai.WorkerService.Outbox;

internal sealed class DatabaseInitializer(
    NpgsqlDataSource dataSource,
    ILogger<DatabaseInitializer> logger)
{
    private const int BatchSize = 500_000;
    private const int TotalRecords = 2_000_000;

    public async Task Execute(CancellationToken stoppingToken = default)
    {
        try
        {
            logger.LogInformation("Starting database initialization with {TotalRecords} mock records.", TotalRecords);

            await InitializeDatabase(stoppingToken);

            logger.LogInformation("Database initialization completed successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while initializing the database.");
        }
    }

    private async Task InitializeDatabase(CancellationToken stoppingToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(stoppingToken);

        // Step 1: Truncate
        logger.LogInformation("Deleting existing records from outbox_messages table.");
        await using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = "TRUNCATE TABLE outbox_messages RESTART IDENTITY;";
            await cmd.ExecuteNonQueryAsync(stoppingToken);
        }

        string typeName = typeof(Domain.Entities.Users.DomainEvents.v1.UserLoggedInEvent).FullName!;
        var now = DateTime.UtcNow;

        // Step 2: COPY with binary importer
        logger.LogInformation("Seeding 2 million records to outbox_messages table.");
        await using (var writer = await connection.BeginBinaryImportAsync(
            "COPY outbox_messages (type, content, occurred_on_utc) FROM STDIN (FORMAT BINARY)", stoppingToken))
        {
            for (int i = 0; i < TotalRecords; i++)
            {
                var userId = Guid.NewGuid();

                var content = new
                {
                    Id = userId,
                    Email = $"user{i}@example.com",
                    LoggedInAtUtc = now
                };

                await writer.StartRowAsync(stoppingToken);
                await writer.WriteAsync(typeName, NpgsqlTypes.NpgsqlDbType.Text, stoppingToken);
                await writer.WriteAsync(JsonSerializer.Serialize(content), NpgsqlTypes.NpgsqlDbType.Jsonb, stoppingToken);
                await writer.WriteAsync(now, NpgsqlTypes.NpgsqlDbType.TimestampTz, stoppingToken);

                if ((i + 1) % BatchSize == 0)
                {
                    logger.LogInformation("Inserted {Count} records", i + 1);
                }
            }

            await writer.CompleteAsync(stoppingToken);
        }
    }
}
