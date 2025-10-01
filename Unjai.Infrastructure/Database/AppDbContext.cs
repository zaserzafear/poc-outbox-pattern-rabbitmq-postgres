using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Unjai.Domain.Entities;
using Unjai.Domain.Primitives;

namespace Unjai.Infrastructure.Database;

internal class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Tenant> Tenants => Set<Tenant>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        foreach (var entityType in modelBuilder.Model
            .GetEntityTypes()
            .Where(t => typeof(IEntityBase).IsAssignableFrom(t.ClrType)))
        {
            var entity = modelBuilder.Entity(entityType.ClrType);

            entity.Property(nameof(IEntityBase.CreatedAt))
                  .HasDefaultValueSql("NOW()")
                  .ValueGeneratedOnAdd();

            entity.Property(nameof(IEntityBase.UpdatedAt))
                  .HasDefaultValueSql("NOW()")
                  .ValueGeneratedOnAddOrUpdate();

            entity.Property(nameof(IEntityBase.IsDeleted))
                  .HasDefaultValue(false);

            var parameter = Expression.Parameter(entityType.ClrType, "e");
            var prop = Expression.Property(parameter, nameof(IEntityBase.IsDeleted));
            var compare = Expression.Equal(prop, Expression.Constant(false));
            var lambda = Expression.Lambda(compare, parameter);

            modelBuilder.Entity(entityType.ClrType).HasQueryFilter(lambda);
        }

        modelBuilder.Entity<Tenant>(entity =>
        {
            entity.ToTable("Tenants");

            entity.HasKey(t => t.Id);

            entity.Property(t => t.Id)
                  .HasDefaultValueSql("uuidv7()");

            entity.Property(t => t.Name)
                  .HasColumnType("varchar(200)")
                  .IsRequired();

            entity.Property(t => t.Code)
                  .HasColumnType("varchar(50)")
                  .IsRequired();

            entity.Property(t => t.CreatedAt)
                  .HasColumnType("timestamp with time zone");

            entity.Property(t => t.UpdatedAt)
                  .HasColumnType("timestamp with time zone");

            entity.Property(t => t.IsDeleted)
                  .HasColumnType("boolean")
                  .HasDefaultValue(false);

            entity.Property(t => t.DeletedAt)
                  .HasColumnType("timestamp with time zone");

            entity.HasIndex(t => t.Name).IsUnique();
            entity.HasIndex(t => t.Code).IsUnique();
        });
    }
}
