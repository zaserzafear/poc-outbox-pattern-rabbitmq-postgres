using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace Unjai.Infrastructure.Messaging;

public sealed class RabbitMqConnectionFactory : IAsyncDisposable
{
    private readonly ILogger<RabbitMqConnectionFactory> _logger;
    private readonly IConnection _connection;

    public RabbitMqConnectionFactory(
        ILogger<RabbitMqConnectionFactory> logger,
        IOptions<RabbitMqOptions> options)
    {
        _logger = logger;
        var cfg = options.Value;

        var factory = new ConnectionFactory
        {
            HostName = cfg.HostName,
            Port = cfg.Port,
            UserName = cfg.UserName,
            Password = cfg.Password,
            VirtualHost = cfg.VirtualHost,
        };

        _connection = factory.CreateConnectionAsync().GetAwaiter().GetResult();
    }

    public IConnection Connection()
    {
        return _connection;
    }

    public async Task<IChannel> CreateChannel()
    {
        var connection = Connection();
        return await connection.CreateChannelAsync();
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection != null)
        {
            await _connection.CloseAsync();
            await _connection.DisposeAsync();
        }
    }
}
