#region Purpose
// Hand-written behavior for the generated teaching Customer aggregate.
#endregion

#region Design
// The generator owns the structure and the private constructor. Create checks the id, the owner
// id, and the name. The nested Invariants validator is private. These types are test fixtures.
#endregion

namespace TimeWarp.Architecture.DomainModel.Orders.Domain;

public sealed partial class Customer
{
  public static Customer Create(CustomerId customerId, TenantId tenantId, string name)
  {
    if (customerId.IsEmpty)
    {
      throw new ArgumentException("CustomerId must be non-empty.", nameof(customerId));
    }

    if (tenantId.IsEmpty)
    {
      throw new ArgumentException("TenantId must be non-empty.", nameof(tenantId));
    }

    ArgumentException.ThrowIfNullOrWhiteSpace(name);
    return new Customer(customerId, tenantId, name);
  }

  private sealed class Invariants : AbstractValidator<Customer>
  {
    public Invariants()
    {
      RuleFor(customer => customer.Name).NotEmpty();
    }
  }
}
