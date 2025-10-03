namespace Unjai.Contracts.Messaging;

public interface IMessagePublisher
{
    Task PublishAsync(string messageType, string body, CancellationToken cancellationToken = default);
}
