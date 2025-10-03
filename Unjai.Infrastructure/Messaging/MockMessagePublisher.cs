using Microsoft.Extensions.Logging;
using Unjai.Contracts.Messaging;

namespace Unjai.Infrastructure.Messaging;

internal sealed class MockMessagePublisher : IMessagePublisher
{
    private readonly ILogger<MockMessagePublisher> _logger;

    public MockMessagePublisher(ILogger<MockMessagePublisher> logger)
    {
        _logger = logger;
    }

    public Task PublishAsync(string messageType, object message, CancellationToken cancellationToken = default)
    {
        _logger.LogTrace("Published message of type {Type}: {Message}", messageType, message);

        return Task.CompletedTask;
    }
}
