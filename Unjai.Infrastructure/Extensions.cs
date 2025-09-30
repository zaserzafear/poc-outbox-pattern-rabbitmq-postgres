using Microsoft.Extensions.DependencyInjection;
using Unjai.Domain.Interfaces.Repositories;
using Unjai.Infrastructure.Repositories;

namespace Unjai.Infrastructure;

public static class Extensions
{
    public static void AddRepositoriesExtension(this IServiceCollection services)
    {
        services.AddScoped<IUsersRepository, UsersRepository>();
    }
}
