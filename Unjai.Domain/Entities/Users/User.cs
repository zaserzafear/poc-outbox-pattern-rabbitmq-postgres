using Unjai.Domain.Primitives;

namespace Unjai.Domain.Entities.Users;

public class User : EntityBase
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Telephone { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
}
