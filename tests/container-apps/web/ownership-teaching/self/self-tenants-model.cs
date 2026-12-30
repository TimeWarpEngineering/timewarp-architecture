#region Purpose
// Class model for an optional self-association whose both ends are single-valued.
#endregion

#region Design
// The ownership teaching library compiles this file, and the generator tests read the same text.
// The foreign key sits on end 1. Both ends are non-navigable. The mapping is one-to-one, so a
// second tenant cannot reference the same tenant. The id type is SelfTenantId so its converter
// does not collide with the teaching TenantId. This is not a product slice. The model name is
// SelfTenants so its ownership document does not collide with the teaching Orders model.
#endregion

namespace TimeWarp.Architecture.DomainModel.SelfTenants;

internal static class SelfTenantsModel
{
  public static global::TimeWarp.Ramani.Classes.ClassModelDefinition Definition() =>
    global::TimeWarp.Ramani.Classes.ClassModel.Named("SelfTenants")
      .Records(global::TimeWarp.Ramani.Classes.RecordEmission.Off)
      .ApplyProfile<DomainProfile>()
      .Class("Tenant", static tenantClassBuilder => tenantClassBuilder
        .Apply(new DomainProfile.AggregateRoot())
        .Apply(new DomainProfile.ApplicationRoot())
        .Attribute("Id", "SelfTenantId", static attributeBuilder => attributeBuilder.Apply(new DomainProfile.Id()))
        .Attribute("Name", "string"))
      .Association(
        "Tenant", "Other", "0..1", "Tenant", "Others", "0..1",
        end1: static associationEndBuilder => associationEndBuilder.NonNavigable(),
        end2: static associationEndBuilder => associationEndBuilder.NonNavigable())
      .Build();
}
