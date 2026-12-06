#region Purpose
// Well-known product role identifiers shared by client and server authorization checks.
#endregion

#region Design
// Product role set (task 147-002): Member, Operator, Administrator, Developer.
// Compile-time Guid constants so SPA and server agree without a round-trip; once issued, an id
// must never change. ERP/accounting sample roles removed — they fought the product narrative.
// GetRoleName reflects over public RoleId fields so display names cannot drift from the id list.
// Features substrate (bare …Features namespace): Admin.Roles, Identity mocks, and SPA policies
// reference well-known ids without TWA0009 cross-slice coupling.
// Role → permission grants live in RolePermissionSeed (task 182); roles are composition only:
//   Member        — default for every passkey principal; self-service only
//   Operator      — marketplace ops; grants reserved until marketplace policies land
//   Administrator — admin.* + self-service
//   Developer     — developer.* + self-service (demos and diagnostics)
#endregion

namespace TimeWarp.Architecture.Features;

public static class RoleIds
{
  public static readonly RoleId MemberRoleId = RoleId.From(new Guid("A1B2C3D4-E5F6-4789-A012-3456789ABCDE"));

  public static readonly RoleId OperatorRoleId = RoleId.From(new Guid("B2C3D4E5-F6A7-4890-B123-456789ABCDEF"));

  public static readonly RoleId AdministratorRoleId = RoleId.From(new Guid("834B9073-D5FF-40B3-938A-968C23FA76CC"));

  public static readonly RoleId DeveloperRoleId = RoleId.From(new Guid("80EE3E0C-A8B6-45D6-BA27-7DEE2691AA42"));

  public static string GetRoleName(RoleId roleId)
  {
    FieldInfo[] roleFields = typeof(RoleIds).GetFields(BindingFlags.Static | BindingFlags.Public);

    foreach (FieldInfo fieldInfo in roleFields)
    {
      if (fieldInfo.FieldType != typeof(RoleId)) continue;

      var fieldRoleId = (RoleId)(fieldInfo.GetValue(null) ?? default(RoleId));
      if (fieldRoleId == roleId) return fieldInfo.Name[..^nameof(RoleId).Length];
    }

    return "Unknown Role";
  }

  [Description("All product role ids (stable order for seed/list UIs).")]
  public static IReadOnlyList<RoleId> All { get; } =
  [
    MemberRoleId,
    OperatorRoleId,
    AdministratorRoleId,
    DeveloperRoleId,
  ];
}
