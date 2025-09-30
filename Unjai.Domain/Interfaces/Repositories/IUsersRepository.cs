using Unjai.Domain.Entities;

namespace Unjai.Domain.Interfaces.Repositories;

public interface IUsersRepository
{
    Task<User?> LoginAsync(string username, string password, CancellationToken cancellationToken = default);
}
