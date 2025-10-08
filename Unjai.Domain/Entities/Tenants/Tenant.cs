using Unjai.Domain.Primitives;

namespace Unjai.Domain.Entities.Tenants;

public sealed class Tenant : EntityBase
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
}
