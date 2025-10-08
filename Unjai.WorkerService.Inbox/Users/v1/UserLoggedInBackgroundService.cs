using System.Text;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Unjai.Domain.Interfaces.Messaging;
using Unjai.Infrastructure.Messaging;

namespace Unjai.WorkerService.Inbox.Users.v1;

public sealed class UserLoggedInBackgroundService : BackgroundService
{
    private readonly ILogger<UserLoggedInBackgroundService> _logger;
    private readonly RabbitMqOptions _rabbitMqOptions;
    private readonly RabbitMqConnectionFactory _rabbitMqConnectionFactory;
    private readonly IEventPublisher _eventPublisher;

    public UserLoggedInBackgroundService(
        ILogger<UserLoggedInBackgroundService> logger,
        IOptions<RabbitMqOptions> options,
        RabbitMqConnectionFactory rabbitMqConnectionFactory
,
        IEventPublisher eventPublisher)
    {
        _logger = logger;
        _rabbitMqOptions = options.Value;
        _rabbitMqConnectionFactory = rabbitMqConnectionFactory;
        _eventPublisher = eventPublisher;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var channel = await _rabbitMqConnectionFactory.CreateChannel();
        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1000, global: false, stoppingToken);

        await channel.ExchangeDeclareAsync(_rabbitMqOptions.ExchangeName, _rabbitMqOptions.ExchangeType, durable: true, cancellationToken: stoppingToken);

        string typeName = typeof(Domain.Entities.Users.DomainEvents.v1.UserLoggedInEvent).FullName!;

        // Ensure queue exists and bound
        await _eventPublisher.EnsureQueueDeclaredAndBoundAsync(typeName, stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (sender, ea) =>
        {
            var message = Encoding.UTF8.GetString(ea.Body.ToArray());
            _logger.LogInformation("Received: {Message}", message);
            await channel.BasicAckAsync(ea.DeliveryTag, false);
        };

        await channel.BasicConsumeAsync(typeName, autoAck: false, consumer: consumer, cancellationToken: stoppingToken);
    }
}
