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

  public IEnumerable<OrderLine> InPositionOrder() => OrderLines.OrderBy(orderLine => orderLine.Position);

  public void AddOrderLine(OrderLineId orderLineId, string sku, int position)
  {
    if (OrderLinesList.Any(orderLine => orderLine.Id == orderLineId))
    {
      throw new InvalidOperationException("Duplicate OrderLineId.");
    }

    OrderLinesList.Add(OrderLine.Create(this, orderLineId, sku, position));
  }

  public void EditOrderLine(OrderLineId orderLineId, string sku, int position) =>
    OrderLinesList.Single(orderLine => orderLine.Id == orderLineId).Edit(sku, position);

  public void RemoveOrderLine(OrderLineId orderLineId) =>
    OrderLinesList.Remove(OrderLinesList.Single(orderLine => orderLine.Id == orderLineId));

  private sealed class Invariants : AbstractValidator<Order>
  {
    public Invariants()
    {
      RuleForEach(order => order.OrderLines).Must(orderLine => !string.IsNullOrWhiteSpace(orderLine.Sku));
      RuleFor(order => order.Note).NotEmpty();
    }
  }
}
