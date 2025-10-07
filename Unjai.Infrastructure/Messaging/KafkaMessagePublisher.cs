using Confluent.Kafka;
using Confluent.Kafka.Extensions.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Unjai.Domain.Dtos;
using Unjai.Domain.Interfaces.Messaging;

namespace Unjai.Infrastructure.Messaging;

internal sealed class KafkaMessagePublisher : IMessagePublisher, IAsyncDisposable
{
    private readonly IProducer<string, string> _producer;
    private readonly ILogger<KafkaMessagePublisher> _logger;
    private readonly string _topic;

    public KafkaMessagePublisher(
        ILogger<KafkaMessagePublisher> logger,
        IOptions<KafkaOptions> kafkaOptions)
    {
        _logger = logger;
        var options = kafkaOptions.Value;
        _topic = options.Topic;

        var producerConfig = new ProducerConfig
        {
            BootstrapServers = options.BootstrapServers,
            Acks = Enum.Parse<Acks>(options.Acks, true),
            EnableIdempotence = options.EnableIdempotence,
            LingerMs = options.LingerMs,
            BatchSize = options.BatchSize,
            CompressionType = Enum.Parse<CompressionType>(options.CompressionType, true),
            QueueBufferingMaxMessages = options.QueueBufferingMaxMessages,
            MaxInFlight = options.MaxInFlight,
            MessageTimeoutMs = options.MessageTimeoutMs
        };

        _producer = new ProducerBuilder<string, string>(producerConfig)
            .SetErrorHandler((_, e) =>
            {
                if (e.IsFatal)
                    _logger.LogError("Kafka fatal error: {Error}", e.Reason);
                else
                    _logger.LogWarning("Kafka warning: {Error}", e.Reason);
            })
            .BuildWithInstrumentation();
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
