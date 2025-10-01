using Microsoft.EntityFrameworkCore;

namespace Unjai.Infrastructure.Database;

internal sealed class WriteDbContext : AppDbContext
{
    public WriteDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }
}
