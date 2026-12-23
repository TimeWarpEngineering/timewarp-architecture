#region Purpose
// The four product roles' seeded names and descriptions, for both role stores.
#endregion

#region Design
// PostgresDbContext seeds the model from this list. After initialization, scaffold an
// incremental migration for seed changes. The pending-model check compares the current
// model with the latest snapshot. UpdateRole can edit seeded names and descriptions.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Roles.Application;

public static class ProductRoleSeed
{
  public static IReadOnlyList<Entry> Roles { get; } =
  [
    new(RoleIds.MemberRoleId, "Member", "Default human principal after passkey login; self-service only."),
    new(RoleIds.OperatorRoleId, "Operator", "Marketplace and job oversight (agentic shop ops)."),
    new(RoleIds.AdministratorRoleId, "Administrator", "Tenant admin: principals, roles, system settings."),
    new(RoleIds.DeveloperRoleId, "Developer", "Template dogfood: demos and diagnostics."),
  ];

  public sealed record Entry(RoleId RoleId, string Name, string Description);
}
