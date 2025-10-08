using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Unjai.Domain.Entities.OutboxMessages;
using Unjai.Domain.Primitives;

namespace Unjai.Infrastructure.Database;

internal class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        foreach (var entityType in modelBuilder.Model
            .GetEntityTypes()
            .Where(t => typeof(EntityBase).IsAssignableFrom(t.ClrType)))
        {
            var entity = modelBuilder.Entity(entityType.ClrType);

            entity.Property(nameof(EntityBase.CreatedAt))
                  .HasDefaultValueSql("NOW()")
                  .ValueGeneratedOnAdd();

            entity.Property(nameof(EntityBase.UpdatedAt))
                  .HasDefaultValueSql("NOW()")
                  .ValueGeneratedOnAddOrUpdate();

            entity.Property(nameof(EntityBase.IsDeleted))
                  .HasDefaultValue(false);

            var parameter = Expression.Parameter(entityType.ClrType, "e");
            var prop = Expression.Property(parameter, nameof(EntityBase.IsDeleted));
            var compare = Expression.Equal(prop, Expression.Constant(false));
            var lambda = Expression.Lambda(compare, parameter);

            modelBuilder.Entity(entityType.ClrType).HasQueryFilter(lambda);
        }

        modelBuilder.Entity<OutboxMessage>(entity =>
        {
            entity.ToTable("outbox_messages");

            entity.HasKey(o => o.Id);

            entity.Property(o => o.Id)
                  .HasColumnName("id")
                  .HasDefaultValueSql("uuidv7()");

            entity.Property(o => o.Type)
                  .HasColumnName("type")
                  .HasMaxLength(255)
                  .IsRequired();

            entity.Property(o => o.Content)
                  .HasColumnName("content")
                  .HasColumnType("jsonb")
                  .IsRequired();

            entity.Property(o => o.OccurredOnUtc)
                  .HasColumnName("occurred_on_utc")
                  .HasColumnType("timestamp with time zone")
                  .IsRequired();

            entity.Property(o => o.ProcessedOnUtc)
                  .HasColumnName("processed_on_utc")
                  .HasColumnType("timestamp with time zone");

            entity.Property(o => o.Error)
                  .HasColumnName("error")
                  .HasColumnType("text");

            entity.HasIndex(o => new { o.OccurredOnUtc, o.ProcessedOnUtc })
                   .HasDatabaseName("idx_outbox_messages_unprocessed")
                   .IncludeProperties(o => new { o.Id, o.Type, o.Content })
                   .HasFilter("\"processed_on_utc\" IS NULL");
        });
    }
}
