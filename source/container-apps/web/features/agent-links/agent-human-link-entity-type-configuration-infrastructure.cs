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
// Grant columns (task 409): GrantedPermissionIds is jsonb (a JSON string array, default '[]'),
// the same converter-plus-comparer shape as SiteSettings.AuthenticationSetupIntendedItemIds.
// GrantsAllPermissions defaults false so existing rows read as "no grant".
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
    builder.Property(link => link.GrantsAllPermissions)
      .IsRequired()
      .HasDefaultValue(false);
    builder.Property(link => link.GrantedPermissionIds)
      .HasColumnType("jsonb")
      .IsRequired()
      .HasDefaultValueSql("'[]'::jsonb")
      .HasConversion(PermissionIdsValueConverter, PermissionIdsValueComparer);
    builder.Property(link => link.GrantExpiresAt);
    builder.Property(link => link.LastDelegatedUseAt);

    builder.Property(link => link.Version)
      .UsePropertyAccessMode(PropertyAccessMode.Property);

    builder.HasIndex(link => new { link.AgentPrincipalId, link.HumanPrincipalId })
      .IsUnique()
      .HasFilter(OpenLinkIndexFilter);
  }

  private static readonly ValueConverter<IReadOnlyList<string>, string> PermissionIdsValueConverter = new(
    ids => PermissionIdsToJson(ids),
    json => PermissionIdsFromJson(json));

  private static readonly ValueComparer<IReadOnlyList<string>> PermissionIdsValueComparer = new(
    (left, right) => PermissionIdsEqual(left, right),
    ids => PermissionIdsHash(ids),
    ids => ids.ToArray());

  private static string PermissionIdsToJson(IReadOnlyList<string> ids) =>
    JsonSerializer.Serialize(ids);

  private static List<string> PermissionIdsFromJson(string json)
  {
    if (string.IsNullOrWhiteSpace(json))
    {
      return [];
    }

    return JsonSerializer.Deserialize<List<string>>(json) ?? [];
  }

  private static bool PermissionIdsEqual(IReadOnlyList<string>? left, IReadOnlyList<string>? right)
  {
    if (ReferenceEquals(left, right))
    {
      return true;
    }

    if (left is null || right is null || left.Count != right.Count)
    {
      return false;
    }

    for (int index = 0; index < left.Count; index++)
    {
      if (!string.Equals(left[index], right[index], StringComparison.Ordinal))
      {
        return false;
      }
    }

    return true;
  }

  private static int PermissionIdsHash(IReadOnlyList<string> ids)
  {
    HashCode hashCode = new();
    foreach (string id in ids)
    {
      hashCode.Add(id, StringComparer.Ordinal);
    }

    return hashCode.ToHashCode();
  }
}
