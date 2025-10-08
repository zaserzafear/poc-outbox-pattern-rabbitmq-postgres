using System.Collections.Concurrent;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using Unjai.Domain.Interfaces.Messaging;

namespace Unjai.Infrastructure.Messaging;

internal sealed class RabbitMqMessaging : IEventPublisher, IAsyncDisposable
{
    private readonly ILogger<RabbitMqMessaging> _logger;
    private readonly IChannel _channel;
    private readonly string _exchange;

    private readonly ConcurrentDictionary<string, SemaphoreSlim> _queueLocks = new();
    private readonly ConcurrentDictionary<string, bool> _declaredQueues = new();

    public RabbitMqMessaging(
        ILogger<RabbitMqMessaging> logger,
        IOptions<RabbitMqOptions> options,
        RabbitMqConnectionFactory rabbitMqConnectionFactory)
    {
        _logger = logger;
        var cfg = options.Value;
        _exchange = cfg.ExchangeName;

        _channel = rabbitMqConnectionFactory.CreateChannel().GetAwaiter().GetResult();

        // Declare exchange
        _channel.ExchangeDeclareAsync(_exchange, cfg.ExchangeType, durable: true).GetAwaiter().GetResult();
    }

    public async Task PublishAsync(string type, string content, CancellationToken cancellationToken = default)
    {
        // Ensure queue exists and bound
        await EnsureQueueDeclaredAndBoundAsync(type, cancellationToken);

        // Publish message
        var body = Encoding.UTF8.GetBytes(content);

        var props = new BasicProperties();
        props.ContentType = "text/plain";
        props.Type = type;
        props.DeliveryMode = DeliveryModes.Persistent;

        await _channel.BasicPublishAsync(
            exchange: _exchange,
            routingKey: type,
            mandatory: true,
            basicProperties: props,
            body: body,
            cancellationToken);
    }

    public async Task EnsureQueueDeclaredAndBoundAsync(string queueName, CancellationToken cancellationToken)
    {
        // Get or create semaphore
        var semaphore = _queueLocks.GetOrAdd(queueName, _ => new SemaphoreSlim(1, 1));

        // Declare + bind queue
        if (!_declaredQueues.ContainsKey(queueName))
        {
            await semaphore.WaitAsync(cancellationToken);
            try
            {
                if (!_declaredQueues.ContainsKey(queueName))
                {
                    await _channel.QueueDeclareAsync(
                        queue: queueName,
                        durable: true,
                        exclusive: false,
                        autoDelete: false,
                        arguments: null,
                        cancellationToken: cancellationToken
                    );

                    await _channel.QueueBindAsync(
                        queue: queueName,
                        exchange: _exchange,
                        routingKey: queueName,
                        arguments: null,
                        cancellationToken: cancellationToken
                    );

                    _declaredQueues[queueName] = true;
                }
            }
            finally
            {
                semaphore.Release();
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_channel != null)
        {
            await _channel.CloseAsync();
            await _channel.DisposeAsync();
        }
    }
}
