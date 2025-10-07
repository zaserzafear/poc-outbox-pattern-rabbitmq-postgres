using Confluent.Kafka;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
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
            .Build();
    }

    public async Task PublishAsync(string type, string content, CancellationToken cancellationToken = default)
    {
        try
        {
            var topicName = $"{_topic}.{type}";

            await _producer.ProduceAsync(topicName, new Message<string, string>
            {
                Key = Guid.NewGuid().ToString(),
                Value = content,
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish message of type {Type}", type);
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
