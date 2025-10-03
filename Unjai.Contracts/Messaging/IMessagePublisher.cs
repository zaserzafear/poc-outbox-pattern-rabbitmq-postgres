namespace Unjai.Contracts.Messaging;

public interface IMessagePublisher
{
    Task PublishAsync(string messageType, object message, CancellationToken cancellationToken = default);
}
