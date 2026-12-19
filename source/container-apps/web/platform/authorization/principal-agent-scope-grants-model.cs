#region Purpose
// Define the PrincipalAgentScopeGrant row and its PostgreSQL mapping.
#endregion

#region Design
// The replace-set store owns these grants independently of the packaged Principal.
// Scope length matches the issuance contract's per-entry ceiling.
#endregion

namespace TimeWarp.Architecture.Authorization;

internal static class PrincipalAgentScopeGrantsModel
{
  public static global::TimeWarp.Ramani.Classes.ClassModelDefinition Definition() =>
    global::TimeWarp.Ramani.Classes.ClassModel.Named("principal-agent-scope-grants")
      .Records(global::TimeWarp.Ramani.Classes.RecordEmission.Off)
      .ApplyProfile<DomainModel.DomainProfile>()
      .Class("PrincipalAgentScopeGrant", static row => row
        .Apply(new DomainModel.DomainProfile.Row(Table: "principal_agent_scopes", Schema: "identity"))
        .Attribute("PrincipalId", "PrincipalId", static id => id.Apply(new DomainModel.DomainProfile.Column(Key: true)))
        .Attribute("Scope", "string", static scope => scope.Apply(new DomainModel.DomainProfile.Column(Key: true, MaxLength: 64))))
      .Build();
}
