using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Unjai.Domain.Entities.OutboxMessages;
using Unjai.Domain.Interfaces.Repositories;
using Unjai.Domain.Primitives;
using Unjai.Infrastructure.Database;

namespace Unjai.Infrastructure.Repositories;

internal sealed class UnitOfWork(WriteDbContext writeDbContext) : IUnitOfWork
{
    private readonly List<OutboxMessage> outboxMessages = new();

    public void AddOutboxMessage<T>(T integrationEvent) where T : class
    {
        ArgumentNullException.ThrowIfNull(integrationEvent);

        var outboxMessage = new OutboxMessage
        {
            Id = Guid.NewGuid(),
            Type = integrationEvent.GetType().FullName!,
            Content = JsonSerializer.Serialize(integrationEvent, integrationEvent.GetType()),
            OccurredOnUtc = DateTime.UtcNow
        };

        outboxMessages.Add(outboxMessage);
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        UpdateBaseEntityFields();

        await using var transaction = await writeDbContext.Database.BeginTransactionAsync(cancellationToken);

        var rowsAffected = await writeDbContext.SaveChangesAsync(cancellationToken);

        if (outboxMessages.Count > 0)
        {
            await writeDbContext.Set<OutboxMessage>().AddRangeAsync(outboxMessages, cancellationToken);
            await writeDbContext.SaveChangesAsync(cancellationToken);

            outboxMessages.Clear();
        }

        await transaction.CommitAsync(cancellationToken);

        return rowsAffected;
    }

    private void UpdateBaseEntityFields()
    {
        var utcNow = DateTime.UtcNow;

        foreach (var entry in writeDbContext.ChangeTracker.Entries<EntityBase>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedAt = utcNow;
                    entry.Entity.UpdatedAt = utcNow;
                    entry.Entity.IsDeleted = false;
                    break;

                case EntityState.Modified:
                    entry.Entity.UpdatedAt = utcNow;
                    break;

                case EntityState.Deleted:
                    entry.State = EntityState.Modified;
                    entry.Entity.IsDeleted = true;
                    entry.Entity.UpdatedAt = utcNow;
                    entry.Entity.DeletedAt = utcNow;
                    break;
            }
        }
    }
}
