#region Purpose
// Define Credential's stored state, defensive binary getters and derived properties.
#endregion

namespace TimeWarp.Identity;

internal static class CredentialsModel
{
  public static global::TimeWarp.Ramani.Classes.ClassModelDefinition Definition() =>
    global::TimeWarp.Ramani.Classes.ClassModel.Named("credentials")
      .Records(global::TimeWarp.Ramani.Classes.RecordEmission.Off)
      .ApplyProfile<DomainModel.DomainProfile>()
      .Class("Credential", static credentialClassBuilder => credentialClassBuilder
        .Apply(new DomainModel.DomainProfile.Entity(UseHolderNamespace: true, StoreOwnedVersion: true))
        .Attribute("Id", "CredentialId", static attributeBuilder => attributeBuilder.Apply(new DomainModel.DomainProfile.Id()))
        .Attribute("PrincipalId", "PrincipalId")
        .Attribute("CredentialType", "CredentialType", static attributeBuilder => attributeBuilder.Apply(new DomainModel.DomainProfile.ReadOnly()))
        .Attribute("Handle", "byte[]", static attributeBuilder => attributeBuilder.Apply(new DomainModel.DomainProfile.Column(CopyOnGetField: "HandleField")))
        .Attribute("PublicMaterial", "byte[]", static attributeBuilder => attributeBuilder.Apply(new DomainModel.DomainProfile.Column(CopyOnGetField: "PublicMaterialField")))
        .Attribute("CreatedAt", "DateTimeOffset", static attributeBuilder => attributeBuilder.Apply(new DomainModel.DomainProfile.ReadOnly()))
        .Attribute("RevokedAt", "DateTimeOffset", "0..1")
        .Attribute("Label", "string", "0..1", static attributeBuilder => attributeBuilder.Apply(new DomainModel.DomainProfile.ReadOnly()))
        .Attribute("Nickname", "string", "0..1")
        .Attribute("RegisteredWith", "RegisteredWith", static attributeBuilder => attributeBuilder.Apply(new DomainModel.DomainProfile.ReadOnly()))
        .Attribute("LastUsedAt", "DateTimeOffset", "0..1")
        .Attribute("AccountHint", "string", "0..1")
        .Attribute("Fingerprint", "string", static attributeBuilder => attributeBuilder.Derived())
        .Attribute("IsRevoked", "bool", static attributeBuilder => attributeBuilder.Derived()))
      .Build();
}
