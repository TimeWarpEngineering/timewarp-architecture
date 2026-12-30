#region Purpose
// Hand-written behavior for the generated self-association Tenant aggregate.
#endregion

#region Design
// The generator owns the structure. The optional foreign key is the second constructor argument.
// The id type is SelfTenantId so its EF converter does not collide with the teaching TenantId.
// Two instances qualify the stem. The nested Invariants validator is private. These types are fixtures.
#endregion

namespace TimeWarp.Architecture.DomainModel.SelfTenants.Domain;

public sealed partial class Tenant
{
  public static Tenant Create(SelfTenantId selfTenantId, string name, SelfTenantId? otherSelfTenantId)
  {
    if (selfTenantId.IsEmpty)
    {
      throw new ArgumentException("SelfTenantId must be non-empty.", nameof(selfTenantId));
    }

    if (otherSelfTenantId is { IsEmpty: true })
    {
      throw new ArgumentException("SelfTenantId must be non-empty.", nameof(otherSelfTenantId));
    }

    ArgumentException.ThrowIfNullOrWhiteSpace(name);
    return new Tenant(selfTenantId, otherSelfTenantId, name);
  }

  private sealed class Invariants : AbstractValidator<Tenant>
  {
    public Invariants()
    {
      RuleFor(tenant => tenant.Name).NotEmpty();
    }
  }
}
