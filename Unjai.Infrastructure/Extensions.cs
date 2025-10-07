using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Unjai.Domain.Interfaces.Messaging;
using Unjai.Domain.Interfaces.Repositories;
using Unjai.Infrastructure.Database;
using Unjai.Infrastructure.Messaging;
using Unjai.Infrastructure.Repositories;

namespace Unjai.Infrastructure;

public static class Extensions
{
    public static void AddDatabaseExtension(this IServiceCollection services,
        string connectionString)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddDbContext<ReadDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddDbContext<WriteDbContext>(options =>
            options.UseNpgsql(connectionString));
    }

    public static void AddRepositoriesExtension(this IServiceCollection services)
    {
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IUsersRepository, UsersRepository>();
    }

    public static void AddMessagingExtension(this IServiceCollection services, Action<KafkaOptions> configure)
    {
        var setting = new KafkaOptions();
        configure(setting); // apply configuration action

        services.Configure(configure); // register for IOptions<KafkaOptions>

        services.AddSingleton<IMessagePublisher, KafkaMessagePublisher>();
    }
}
