#region Purpose
// Default role → permission grant map for greenfield bootstrap and in-memory store seed.
#endregion

#region Design
// Task 182-001: product roles (RoleIds) are mutable bundles of PermissionIds. This map is the
// template seed that keeps server + SPA permission expansion observably equivalent to the
// pre-182 role-gated surface (Administrator → admin.*, Developer → developer.*, all → self-service).
//   Administrator — all admin.* + settings.write + self-service (first Create claims this role)
//   Member        — self-service only (default effective role when store empty)
//   Developer     — developer.* + self-service (demos / diagnostics)
//   Operator      — self-service only until marketplace policies land; Operator-only grants reserved
// Self-service includes credential.manage.self so human sessions may list/add/revoke
// own credentials via PermissionIds (replaces the old credential-management assertion policy).
// InMemoryRoleStore and PostgresDbContext.HasData use these same default grants.
// Admin UI mutates grants via SetRolePermissions with
// protected-core on Administrator (AdminPermissions cannot be stripped).
// Task 378: Administrator also receives feedback.read / note / severity / status. Those ids are
// not admin.*, so they stay out of AdminPermissions and are not protected core. Member,
// Developer, and Operator do not receive them.
// Platform cluster — same consumers as RoleIds / IRolePermissionStore without TWA0009.
// DefaultGrants: RoleId → permission ids. Keys cover every All entry so seed UIs and stores never
// invent missing product roles.
#endregion

namespace TimeWarp.Architecture.Authorization;

public static class RolePermissionSeed
{
  public static IReadOnlyList<string> SelfServicePermissions { get; } =
  [
    PermissionIds.ProfileRead,
    PermissionIds.ProfileWrite,
    PermissionIds.SettingsRead,
    PermissionIds.CredentialManageSelf,
    PermissionIds.AgentLinkManageSelf,
    PermissionIds.FeedbackFileSelf,
  ];

  public static IReadOnlyList<string> AdminPermissions { get; } =
  [
    PermissionIds.AdminAccess,
    PermissionIds.AdminRolesRead,
    PermissionIds.AdminRolesManage,
    PermissionIds.AdminPrincipalsRead,
    PermissionIds.AdminPrincipalsManage,
    PermissionIds.AdminProfilesRead,
    PermissionIds.AdminFeedbackRead,
    PermissionIds.AdminFeedbackManage,
    PermissionIds.AdminJobsRead,
    PermissionIds.AdminJobsManage,
  ];

  public static IReadOnlyList<string> DeveloperPermissions { get; } =
  [
    PermissionIds.DeveloperAccess,
    PermissionIds.DeveloperClaimsRead,
  ];

  public static IReadOnlyDictionary<RoleId, IReadOnlyList<string>> DefaultGrants { get; } =
    new Dictionary<RoleId, IReadOnlyList<string>>
    {
      [RoleIds.AdministratorRoleId] =
      [
        .. AdminPermissions,
        PermissionIds.SettingsWrite,
        PermissionIds.FeedbackRead,
        PermissionIds.FeedbackNote,
        PermissionIds.FeedbackSeverity,
        PermissionIds.FeedbackStatus,
        .. SelfServicePermissions,
      ],
      [RoleIds.MemberRoleId] =
      [
        .. SelfServicePermissions,
      ],
      [RoleIds.DeveloperRoleId] =
      [
        .. DeveloperPermissions,
        .. SelfServicePermissions,
      ],
      [RoleIds.OperatorRoleId] =
      [
        .. SelfServicePermissions,
      ],
    };
}
