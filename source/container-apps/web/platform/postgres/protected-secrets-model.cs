#region Purpose
// Define the protected secret row and its PostgreSQL mapping.
#endregion

#region Design
// Each name identifies one secret. Data Protection payloads have variable length, so
// ciphertext stays unbounded. Only the short display suffix is stored in the clear.
#endregion

namespace TimeWarp.Architecture.Secrets;

internal static class ProtectedSecretsModel
{
  public static global::TimeWarp.Ramani.Classes.ClassModelDefinition Definition() =>
    global::TimeWarp.Ramani.Classes.ClassModel.Named("protected-secrets")
      .Records(global::TimeWarp.Ramani.Classes.RecordEmission.Off)
      .ApplyProfile<DomainModel.DomainProfile>()
      .Class("ProtectedSecret", static secret => secret
        .Apply(new DomainModel.DomainProfile.Row(Table: "protected_secrets", Schema: "secrets"))
        .Attribute("Name", "string", static name => name.Apply(new DomainModel.DomainProfile.Column(Key: true, MaxLength: 128)))
        .Attribute("Purpose", "string", static purpose => purpose.Apply(new DomainModel.DomainProfile.Column(MaxLength: 256)))
        .Attribute("Ciphertext", "string")
        .Attribute("Suffix", "string", static suffix => suffix.Apply(new DomainModel.DomainProfile.Column(MaxLength: 8)))
        .Attribute("SetAt", "DateTimeOffset")
        .Attribute("SetByPrincipalId", "PrincipalId"))
      .Build();
}
