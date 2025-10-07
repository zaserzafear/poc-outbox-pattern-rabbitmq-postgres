using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using Unjai.Domain.Interfaces.Messaging;

namespace Unjai.Infrastructure.Messaging;

internal sealed class RabbitMqPublisher : IMessagePublisher, IAsyncDisposable
{
    private readonly ILogger<RabbitMqPublisher> _logger;
    private readonly IConnection _connection;
    private readonly IChannel _channel;
    private readonly string _exchange;

    public RabbitMqPublisher(
        ILogger<RabbitMqPublisher> logger,
        IOptions<RabbitMqOptions> options)
    {
        _logger = logger;
        var cfg = options.Value;
        _exchange = cfg.ExchangeName;

        var factory = new ConnectionFactory
        {
            HostName = cfg.HostName,
            Port = cfg.Port,
            UserName = cfg.UserName,
            Password = cfg.Password,
            VirtualHost = cfg.VirtualHost,
        };

        _connection = factory.CreateConnectionAsync().GetAwaiter().GetResult();
        _channel = _connection.CreateChannelAsync().GetAwaiter().GetResult();

        // Declare exchange
        _channel.ExchangeDeclareAsync(_exchange, cfg.ExchangeType, durable: true).GetAwaiter().GetResult();
    }

    public async Task PublishAsync(string type, string content, CancellationToken cancellationToken = default)
    {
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
            cancellationToken
        );
    }

    public Task FlushAsync(CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        if (_channel != null)
        {
            await _channel.CloseAsync();
            await _channel.DisposeAsync();
        }

        if (_connection != null)
        {
            await _connection.CloseAsync();
            await _connection.DisposeAsync();
        }
    }
}
