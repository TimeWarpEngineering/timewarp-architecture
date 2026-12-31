#region Purpose
// Define Principal's stored state and derived predicates for the identity library.
#endregion

namespace TimeWarp.Identity;

internal static class PrincipalsModel
{
  public static global::TimeWarp.Ramani.Classes.ClassModelDefinition Definition() =>
    global::TimeWarp.Ramani.Classes.ClassModel.Named("principals")
      .Records(global::TimeWarp.Ramani.Classes.RecordEmission.Off)
      .ApplyProfile<DomainModel.DomainProfile>()
      .Class("Principal", static principalClassBuilder => principalClassBuilder
        .Apply(new DomainModel.DomainProfile.Entity(UseHolderNamespace: true, StoreOwnedVersion: true))
        .Apply(new DomainModel.DomainProfile.ExportKey())
        .Attribute("Id", "PrincipalId", static attributeBuilder => attributeBuilder.Apply(new DomainModel.DomainProfile.Id()))
        .Attribute("PrincipalKind", "PrincipalKind", static attributeBuilder => attributeBuilder.Apply(new DomainModel.DomainProfile.ReadOnly()))
        .Attribute("TrustTier", "TrustTier")
        .Attribute("IsQuarantined", "bool")
        .Attribute("CreatedAt", "DateTimeOffset", static attributeBuilder => attributeBuilder.Apply(new DomainModel.DomainProfile.ReadOnly()))
        .Attribute("DisplayName", "string", "0..1")
        .Attribute("MergedIntoPrincipalId", "PrincipalId", "0..1")
        .Attribute("IsActive", "bool", static flagAttributeBuilder => flagAttributeBuilder.Derived())
        .Attribute("IsFundedAndActive", "bool", static flagAttributeBuilder => flagAttributeBuilder.Derived()))
      .Build();
}
