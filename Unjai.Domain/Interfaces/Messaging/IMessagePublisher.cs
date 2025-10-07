namespace Unjai.Domain.Interfaces.Messaging;

public interface IMessagePublisher
{
    Task PublishAsync(string type, string content, CancellationToken cancellationToken = default);
    Task FlushAsync(CancellationToken cancellationToken = default);
}
