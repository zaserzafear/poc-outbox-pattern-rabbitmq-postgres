using Npgsql;
using Unjai.Infrastructure;
using Unjai.Infrastructure.Messaging;
using Unjai.WorkerService.Outbox;

var builder = Host.CreateApplicationBuilder(args);
var configuration = builder.Configuration;

builder.ConfigureOpenTelemetry();

var connectionString = configuration.GetConnectionString("UnjaiDb")
            ?? throw new InvalidOperationException("Missing connection string: UnjaiDb");
builder.Services.AddSingleton(_ =>
{
    return new NpgsqlDataSourceBuilder(connectionString).Build();
});

var kafkaOptions = configuration.GetSection("Kafka").Get<KafkaOptions>()!;

builder.Services.AddMessagingExtension(kafka =>
{
    kafka.BootstrapServers = kafkaOptions.BootstrapServers;
    kafka.Topic = kafkaOptions.Topic;
    kafka.Acks = kafkaOptions.Acks;
    kafka.EnableIdempotence = kafkaOptions.EnableIdempotence;
    kafka.LingerMs = kafkaOptions.LingerMs;
    kafka.BatchSize = kafkaOptions.BatchSize;
    kafka.CompressionType = kafkaOptions.CompressionType;
    kafka.QueueBufferingMaxMessages = kafkaOptions.QueueBufferingMaxMessages;
    kafka.MaxInFlight = kafkaOptions.MaxInFlight;
    kafka.MessageTimeoutMs = kafkaOptions.MessageTimeoutMs;
});

builder.Services.AddSingleton<DatabaseInitializer>();
builder.Services.AddScoped<OutboxProcessor>();
builder.Services.AddHostedService<OutboxBackgroundService>();

var host = builder.Build();

using (var scope = host.Services.CreateScope())
{
    var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
    bool runInitializer = config.GetValue<bool>("OutboxMessage:Initializer");

    if (runInitializer)
    {
        var initializer = scope.ServiceProvider.GetRequiredService<DatabaseInitializer>();
        await initializer.Execute();
    }
}

await host.RunAsync();
