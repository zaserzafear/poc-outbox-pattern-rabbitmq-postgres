using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Unjai.Contracts.Messaging;
using Unjai.Domain.Interfaces.Repositories;
using Unjai.Infrastructure.Configurations;
using Unjai.Infrastructure.Database;
using Unjai.Infrastructure.Messaging;
using Unjai.Infrastructure.Repositories;

namespace Unjai.Infrastructure;

public static class Extensions
{
    public static void AddInfrastructureExtension(this IServiceCollection services,
        Action<InfrastructureOptions> configureOptions)
    {
        var options = new InfrastructureOptions();
        configureOptions(options);

        services.AddDatabaseExtension(options.PostgreSqlConnectionString);
        services.AddRepositoriesExtension();
    }

    private static void AddDatabaseExtension(this IServiceCollection services,
        string connectionString)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddDbContext<ReadDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddDbContext<WriteDbContext>(options =>
            options.UseNpgsql(connectionString));
    }

    private static void AddRepositoriesExtension(this IServiceCollection services)
    {
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IUsersRepository, UsersRepository>();
    }

    public static void AddMessagingExtension(this IServiceCollection services)
    {
        services.AddSingleton<IMessagePublisher, MockMessagePublisher>();
    }
}
