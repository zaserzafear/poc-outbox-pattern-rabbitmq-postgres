using Unjai.Domain.Dtos;

namespace Unjai.Domain.Interfaces.Messaging;

public interface IMessagePublisher
{
    Task PublishAsync(OutboxMessageDto message, CancellationToken cancellationToken = default);
    Task FlushAsync(CancellationToken cancellationToken = default);
}
