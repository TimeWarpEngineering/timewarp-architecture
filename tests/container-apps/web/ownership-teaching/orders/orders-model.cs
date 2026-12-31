#region Purpose
// Teaching class model for strict ownership: Tenant aggregates Orders and Customers, Order
// references Customer, and Order composes Line values and OrderLine entities.
#endregion

#region Design
// The ownership teaching library compiles this file, and the generator tests read the same text, so the
// database assertions and the emitted mapping cannot drift. It is not a product slice. The holder
// namespace sits under DomainProfile, so the profile needs no using. Ramani types are fully
// qualified. Records stay off because the architecture generators own the types. End 1 is the
// owner. Both ends of each aggregation and of the association are non-navigable. Line is a value
// object, so the composition stays OwnsMany and a strict model emits the owner-column trigger.
#endregion

namespace TimeWarp.Architecture.DomainModel.Orders;

internal static class OrdersModel
{
  public static global::TimeWarp.Ramani.Classes.ClassModelDefinition Definition() =>
    global::TimeWarp.Ramani.Classes.ClassModel.Named("Orders")
      .Records(global::TimeWarp.Ramani.Classes.RecordEmission.Off)
      .ApplyProfile<DomainProfile>()
      .Class("Tenant", static tenantClassBuilder => tenantClassBuilder
        .Apply(new DomainProfile.AggregateRoot())
        .Apply(new DomainProfile.ApplicationRoot())
        .Attribute("Id", "TenantId", static attributeBuilder => attributeBuilder.Apply(new DomainProfile.Id()))
        .Attribute("Name", "string"))
      .Class("Customer", static customerClassBuilder => customerClassBuilder
        .Apply(new DomainProfile.AggregateRoot())
        .Attribute("Id", "CustomerId", static attributeBuilder => attributeBuilder.Apply(new DomainProfile.Id()))
        .Attribute("Name", "string"))
      .Class("Order", static orderClassBuilder => orderClassBuilder
        .Apply(new DomainProfile.AggregateRoot())
        .Attribute("Id", "OrderId", static attributeBuilder => attributeBuilder.Apply(new DomainProfile.Id()))
        .Attribute("Note", "string"))
      .Class("Line", static lineClassBuilder => lineClassBuilder
        .Apply(new DomainProfile.ValueObject())
        .Attribute("Sku", "string"))
      .Class("OrderLine", static lineClassBuilder => lineClassBuilder
        .Apply(new DomainProfile.Entity())
        .Attribute("Id", "OrderLineId", static attributeBuilder => attributeBuilder.Apply(new DomainProfile.Id()))
        .Attribute("Sku", "string")
        .Attribute("Position", "int"))
      .Composition(
        "Order", "OrderLines", "0..*", "OrderLine", "Order", "1",
        wholeEnd: static associationEndBuilder => associationEndBuilder.Apply(new DomainProfile.Owned()),
        partEnd: static associationEndBuilder => associationEndBuilder.NonNavigable())
      .Association(
        "OrderLine", "Customer", "1", "Customer", "OrderLines", "0..*",
        end1: static associationEndBuilder => associationEndBuilder.NonNavigable(),
        end2: static associationEndBuilder => associationEndBuilder.NonNavigable())
      .Aggregation(
        "Tenant", "Orders", "0..*", "Order", "Tenant", "1",
        wholeEnd: static associationEndBuilder => associationEndBuilder.NonNavigable(),
        partEnd: static associationEndBuilder => associationEndBuilder.NonNavigable())
      .Aggregation(
        "Tenant", "Customers", "0..*", "Customer", "Tenant", "1",
        wholeEnd: static associationEndBuilder => associationEndBuilder.NonNavigable(),
        partEnd: static associationEndBuilder => associationEndBuilder.NonNavigable())
      .Association(
        "Order", "Customer", "1", "Customer", "Orders", "0..*",
        end1: static associationEndBuilder => associationEndBuilder.NonNavigable(),
        end2: static associationEndBuilder => associationEndBuilder.NonNavigable())
      .Composition(
        "Order", "Lines", "0..*", "Line", "Order", "1",
        wholeEnd: static associationEndBuilder => associationEndBuilder.Apply(new DomainProfile.Owned()),
        partEnd: static associationEndBuilder => associationEndBuilder.NonNavigable())
      .Build();
}
