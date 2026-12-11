#region Purpose
// EF Core mapping for AgentHumanLink: schema/table, TypedId key, Version concurrency token.
#endregion

#region Design
// Schema-per-slice on the single PostgresDbContext: table and PostgreSQL schema are both
// "agent_links". Version IsConcurrencyToken is supplied by AggregateVersionConvention.
// PrincipalId conversions are explicit exemplars (same as PrincipalEntityTypeConfiguration).
// Pair uniqueness is a filtered unique index on Pending/Approved only — Denied and Revoked rows
// may repeat so the same agent+human pair can be requested again after denial or revocation.
// OpenLinkIndexFilter names the column through nameof (the column is the property name; there is
// no HasColumnName), so a property rename cannot leave the filter stale again (task 606). The
// model-mapping test checks it against the mapped column name.
#endregion

namespace TimeWarp.Architecture.Features.AgentLinks.Infrastructure;

public sealed class AgentHumanLinkEntityTypeConfiguration : IEntityTypeConfiguration<AgentHumanLink>
{
  public const string SchemaName = "agent_links";
  public const string TableName = "agent_links";

  public static string OpenLinkIndexFilter { get; } =
    $"\"{nameof(AgentHumanLink.AgentHumanLinkStatus)}\" IN ({(int)AgentHumanLinkStatus.Pending}, {(int)AgentHumanLinkStatus.Approved})";

  public void Configure(EntityTypeBuilder<AgentHumanLink> builder)
  {
    builder.ToTable(TableName, SchemaName);

    builder.HasKey(link => link.Id);

    builder.Property(link => link.Id)
      .HasConversion(
        id => id.Value,
        value => AgentHumanLinkId.From(value))
      .ValueGeneratedNever();

    builder.Property(link => link.AgentPrincipalId).IsRequired();
    builder.Property(link => link.HumanPrincipalId).IsRequired();

    builder.Property(link => link.AgentHumanLinkStatus).IsRequired();
    builder.Property(link => link.CreatedAt).IsRequired();
    builder.Property(link => link.DecidedAt);
    builder.Property(link => link.RevokedAt);

    builder.Property(link => link.Version)
      .UsePropertyAccessMode(PropertyAccessMode.Property);

    builder.HasIndex(link => new { link.AgentPrincipalId, link.HumanPrincipalId })
      .IsUnique()
      .HasFilter(OpenLinkIndexFilter);
  }
}
