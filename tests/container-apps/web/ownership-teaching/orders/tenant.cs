#region Purpose
// Hand-written behavior for the generated teaching Tenant aggregate.
#endregion

#region Design
// The generator owns the structure and the private constructor. Create is the only way to build a
// Tenant. The nested Invariants validator is private so assembly scanning does not register it as
// a request validator. These types are test fixtures, not a product slice.
#endregion

namespace TimeWarp.Architecture.DomainModel.Orders.Domain;

public sealed partial class Tenant
{
  public static Tenant Create(TenantId tenantId, string name)
  {
    if (tenantId.IsEmpty)
    {
      throw new ArgumentException("TenantId must be non-empty.", nameof(tenantId));
    }

    ArgumentException.ThrowIfNullOrWhiteSpace(name);
    return new Tenant(tenantId, name);
  }

  private sealed class Invariants : AbstractValidator<Tenant>
  {
    public Invariants()
    {
      RuleFor(tenant => tenant.Name).NotEmpty();
    }
  }
}
