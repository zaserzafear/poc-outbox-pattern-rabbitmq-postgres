using Unjai.Domain.Entities.Users;
using Unjai.Domain.Interfaces.Repositories;

namespace Unjai.Infrastructure.Repositories;

internal sealed class UsersRepository : IUsersRepository
{
    public Task<User?> LoginAsync(string username, string password, CancellationToken cancellationToken = default)
    {
        if (username == "test@example.com" && password == "1234")
        {
            var user = new User
            {
                Id = Guid.NewGuid(),
                DisplayName = "Test User",
                Email = username,
                PasswordHash = password,
                Telephone = "0123456789",
                Username = username
            };

            return Task.FromResult<User?>(user);
        }

        return Task.FromResult<User?>(null);
    }
}
