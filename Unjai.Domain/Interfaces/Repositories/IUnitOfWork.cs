namespace Unjai.Domain.Interfaces.Repositories;

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    void AddOutboxMessage<T>(T integrationEvent) where T : class;
}
