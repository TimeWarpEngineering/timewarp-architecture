#region Purpose
// Define the AgentHumanLink aggregate structure and PostgreSQL mapping.
#endregion

#region Design
// Only Pending and Approved links reserve the principal pair. The configuration partial
// derives the filter from the status property and enum and supplies JSON conversion and
// comparison. Both grant defaults represent a link with no delegated permissions.
#endregion

namespace TimeWarp.Architecture.Features.AgentLinks;

internal static class AgentHumanLinksModel
{
  public static global::TimeWarp.Ramani.Classes.ClassModelDefinition Definition() =>
    global::TimeWarp.Ramani.Classes.ClassModel.Named("agent-human-links")
      .Records(global::TimeWarp.Ramani.Classes.RecordEmission.Off)
      .ApplyProfile<DomainModel.DomainProfile>()
      .Class("AgentHumanLink", static linkClassBuilder => linkClassBuilder
        .Apply(new DomainModel.DomainProfile.AggregateRoot(Table: "agent_links", Schema: "agent_links"))
        .Apply(new DomainModel.DomainProfile.Index("AgentPrincipalId, HumanPrincipalId", Unique: true, FilterMember: "OpenLinkIndexFilter"))
        .Attribute("Id", "AgentHumanLinkId", static attributeBuilder => attributeBuilder.Apply(new DomainModel.DomainProfile.Id()))
        .Attribute("AgentPrincipalId", "PrincipalId", static attributeBuilder => attributeBuilder.Apply(new DomainModel.DomainProfile.ReadOnly()))
        .Attribute("HumanPrincipalId", "PrincipalId", static attributeBuilder => attributeBuilder.Apply(new DomainModel.DomainProfile.ReadOnly()))
        .Attribute("AgentHumanLinkStatus", "Domain.AgentHumanLinkStatus")
        .Attribute("CreatedAt", "DateTimeOffset", static attributeBuilder => attributeBuilder.Apply(new DomainModel.DomainProfile.ReadOnly()))
        .Attribute("DecidedAt", "DateTimeOffset", "0..1")
        .Attribute("RevokedAt", "DateTimeOffset", "0..1")
        .Attribute("GrantsAllPermissions", "bool", static flagAttributeBuilder => flagAttributeBuilder.Apply(new DomainModel.DomainProfile.Column(DefaultValue: false)))
        .Attribute("GrantedPermissionIds", "string", "0..*", static idsAttributeBuilder => idsAttributeBuilder
          .Apply(new DomainModel.DomainProfile.JsonbStringList("PermissionIdsValueConverter", "PermissionIdsValueComparer"))
          .Apply(new DomainModel.DomainProfile.Column(DefaultValueSql: "'[]'::jsonb")))
        .Attribute("GrantExpiresAt", "DateTimeOffset", "0..1")
        .Attribute("LastDelegatedUseAt", "DateTimeOffset", "0..1"))
      .Build();
}
