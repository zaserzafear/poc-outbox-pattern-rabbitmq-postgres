using Azure.Messaging.ServiceBus;
using Unjai.Contracts.Messaging;

namespace Unjai.Infrastructure.Messaging;

internal sealed class AzureServiceBusPublisher : IMessagePublisher
{
    private readonly ServiceBusClient _client;
    private readonly ServiceBusSender _sender;

    public AzureServiceBusPublisher(ServiceBusClient client, string queueName)
    {
        _client = client;
        _sender = client.CreateSender(queueName);
    }

    public async Task PublishAsync(string messageType, string body, CancellationToken cancellationToken = default)
    {
        var sbMessage = new ServiceBusMessage(body)
        {
            Subject = messageType
        };

        await _sender.SendMessageAsync(sbMessage, cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await _sender.DisposeAsync();
        await _client.DisposeAsync();
    }
}
