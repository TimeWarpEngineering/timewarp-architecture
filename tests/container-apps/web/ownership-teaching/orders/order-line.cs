#region Purpose
// Internal construction and edits for the teaching Order's identified lines.
#endregion

namespace TimeWarp.Architecture.DomainModel.Orders.Domain;

public sealed partial class OrderLine
{
  internal static OrderLine Create(Order order, OrderLineId orderLineId, string sku, int position)
  {
    ArgumentNullException.ThrowIfNull(order);
    if (orderLineId.IsEmpty)
    {
      throw new ArgumentException("OrderLineId must be non-empty.", nameof(orderLineId));
    }

    return new OrderLine(orderLineId, order.Id, order.CustomerId, sku, position);
  }

  internal void Edit(string sku, int position)
  {
    Sku = sku;
    Position = position;
  }
}
