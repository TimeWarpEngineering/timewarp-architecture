#region Purpose
// Hand-written behavior for the generated teaching Order aggregate.
#endregion

#region Design
// The generator owns the structure, the private constructor, and the LinesList backing field.
// Create adds the first line through that field. AddLine and RemoveLine are the mutations the
// cascade test uses. The nested Invariants validator is private. These types are test fixtures.
#endregion

namespace TimeWarp.Architecture.DomainModel.Orders.Domain;

public sealed partial class Order
{
  public static Order Create(OrderId orderId, TenantId tenantId, CustomerId customerId, string note, Line line)
  {
    if (orderId.IsEmpty)
    {
      throw new ArgumentException("OrderId must be non-empty.", nameof(orderId));
    }

    if (tenantId.IsEmpty)
    {
      throw new ArgumentException("TenantId must be non-empty.", nameof(tenantId));
    }

    if (customerId.IsEmpty)
    {
      throw new ArgumentException("CustomerId must be non-empty.", nameof(customerId));
    }

    ArgumentException.ThrowIfNullOrWhiteSpace(note);
    ArgumentNullException.ThrowIfNull(line);
    Order order = new(orderId, tenantId, customerId, note);
    order.LinesList.Add(line);
    return order;
  }

  public void AddLine(Line line)
  {
    ArgumentNullException.ThrowIfNull(line);
    LinesList.Add(line);
  }

  public void RemoveLine(Line line)
  {
    ArgumentNullException.ThrowIfNull(line);
    LinesList.Remove(line);
  }

  private sealed class Invariants : AbstractValidator<Order>
  {
    public Invariants()
    {
      RuleFor(order => order.Note).NotEmpty();
    }
  }
}
