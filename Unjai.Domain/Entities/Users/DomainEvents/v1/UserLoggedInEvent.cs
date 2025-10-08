using Unjai.Domain.Primitives;

namespace Unjai.Domain.Entities.Users.DomainEvents.v1;

public sealed record UserLoggedInEvent(Guid UserId, string Email, DateTime LoggedInAtUtc) : IDomainEvent { };
