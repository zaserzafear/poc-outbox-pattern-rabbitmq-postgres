namespace Unjai.Contracts.Events.Users;

public sealed record LoginIntegrationEvent(Guid Id, string Email, DateTime LoggedInAtUtc);
