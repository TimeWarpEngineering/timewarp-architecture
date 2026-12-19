#region Purpose
// EF Core mapping for PrincipalRoleAssignment → identity.principal_roles.
#endregion

#region Design
// This host join is not modelled yet. No aggregate currently owns it.
// Its placement is a modelled «Row» of its own, not part of an aggregate; task 638-007 ports it.
// Schema "identity" next to principals/credentials. Literal "identity" (not a
// reference to PrincipalEntityTypeConfiguration) — TWA0009 forbids Admin.Principals →
// Identity.Infrastructure slice coupling. Composite key; PrincipalId Guid conversion matches
// principal mapping. Discovered via ApplyConfigurationsFromAssembly on PostgresDbContext.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Principals.Infrastructure;

public sealed class PrincipalRoleAssignmentEntityTypeConfiguration
  : IEntityTypeConfiguration<PrincipalRoleAssignment>
{
  public const string SchemaName = "identity";
  public const string TableName = "principal_roles";

  public void Configure(EntityTypeBuilder<PrincipalRoleAssignment> builder)
  {
    builder.ToTable(TableName, SchemaName);

    builder.HasKey(row => new { row.PrincipalId, row.RoleId });

    builder.Property(row => row.PrincipalId)
      .HasConversion(
        id => id.Value,
        value => PrincipalId.From(value))
      .IsRequired();

    builder.Property(row => row.RoleId).IsRequired();
  }
}
