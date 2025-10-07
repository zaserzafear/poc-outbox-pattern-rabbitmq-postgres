using Confluent.Kafka;
using Microsoft.Extensions.Logging;
using Unjai.Domain.Dtos;
using Unjai.Domain.Interfaces.Messaging;

namespace Unjai.Infrastructure.Messaging;

internal sealed class KafkaMessagePublisher : IMessagePublisher, IAsyncDisposable
{
    private readonly IProducer<string, string> _producer;
    private readonly ILogger<KafkaMessagePublisher> _logger;
    private readonly string _topic;

    public KafkaMessagePublisher(ILogger<KafkaMessagePublisher> logger)
    {
        _logger = logger;
        _topic = "outbox-messages";

        var producerConfig = new ProducerConfig
        {
            BootstrapServers = "localhost:19092,localhost:19093,localhost:19094",
            Acks = Acks.All,
            EnableIdempotence = true,
            LingerMs = 10,
            BatchSize = 64 * 1024,
            CompressionType = CompressionType.Snappy,
            QueueBufferingMaxMessages = 100000,
            MaxInFlight = 5,
            MessageTimeoutMs = 10000
        };

        _producer = new ProducerBuilder<string, string>(producerConfig)
            .SetErrorHandler((_, e) =>
            {
                if (e.IsFatal)
                    _logger.LogError("Kafka fatal error: {Error}", e.Reason);
                else
                    _logger.LogWarning("Kafka warning: {Error}", e.Reason);
            })
            .Build();
    }

    public async Task PublishAsync(OutboxMessageDto message, CancellationToken cancellationToken = default)
    {
        try
        {
            await _producer.ProduceAsync(_topic, new Message<string, string>
            {
                Key = message.Id.ToString(),
                Value = message.Content
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish message {MessageId}", message.Id);
            throw;
        }
    }

    public Task FlushAsync(CancellationToken cancellationToken = default)
    {
        _producer.Flush(cancellationToken);
        return Task.CompletedTask;
    }

    public ValueTask DisposeAsync()
    {
        _producer.Flush(TimeSpan.FromSeconds(5));
        _producer.Dispose();
        return ValueTask.CompletedTask;
    }
}
