namespace Unjai.Domain.Dtos;

public record OutboxMessageDto(Guid Id, string Type, string Content);
