namespace Unjai.Domain.Interfaces.Messaging;

public interface IEventPublisher
{
    Task PublishAsync(string type, string content, CancellationToken cancellationToken = default);
    Task EnsureQueueDeclaredAndBoundAsync(string queueName, CancellationToken cancellationToken);
}
