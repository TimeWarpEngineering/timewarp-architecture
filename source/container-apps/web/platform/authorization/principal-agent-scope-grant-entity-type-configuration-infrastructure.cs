#region Purpose
// EF Core mapping for PrincipalAgentScopeGrant → identity.principal_agent_scopes.
#endregion

#region Design
// This host join is not modelled yet. No aggregate currently owns it.
// Task 638 will decide whether to model it in an aggregate or as a separate Ramani row.
// Task 466: schema "identity". PrincipalId Guid conversion matches principal_roles. Scope
// length matches the issuance contract's per-entry ceiling (64).
#endregion

namespace TimeWarp.Architecture.Authorization;

public sealed class PrincipalAgentScopeGrantEntityTypeConfiguration
  : IEntityTypeConfiguration<PrincipalAgentScopeGrant>
{
  public const string SchemaName = "identity";
  public const string TableName = "principal_agent_scopes";

  public void Configure(EntityTypeBuilder<PrincipalAgentScopeGrant> builder)
  {
    builder.ToTable(TableName, SchemaName);

    builder.HasKey(row => new { row.PrincipalId, row.Scope });

    builder.Property(row => row.PrincipalId)
      .HasConversion(
        id => id.Value,
        value => PrincipalId.From(value))
      .IsRequired();

    builder.Property(row => row.Scope)
      .IsRequired()
      .HasMaxLength(64);
  }
}
