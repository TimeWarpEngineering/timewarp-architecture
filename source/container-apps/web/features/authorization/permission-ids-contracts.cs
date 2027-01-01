#region Purpose
// Compile-time permission (capability) id registry shared by contracts, SPA, and evaluator.
#endregion

#region Design
// Task 182-001 / disposition: dotted lowercase `<area>.<concern>.<verb>` strings are the
// product vocabulary for enforcement (policy name == permission id). Not Guid — OpenFGA/Cedar
// and human-readable logs want strings; stability is "do not rename issued ids," same policy as
// RoleIds. Features substrate (bare …Features) so Admin/Identity/SPA can reference without
// TWA0009. Admin read/manage split is intentional teaching surface (roles.read ≠ roles.manage).
// All is the ordered catalog for seed UIs, SPA projection, and evaluator output stability.
// ClaimType is the SPA claim type projected from GetCurrentSession.Permissions —
// server enforcement never reads permission claims; it always routes through IPermissionEvaluator.
// Policy registration: AddPermissionPolicies (server requirement) + AddPermissionClaimPolicies
// (SPA RequireClaim). This registry is the only SSOT for permission strings.
// Agent-facing ids: identity.read, credential.manage.self, demo.invoke map from
// AgentScopes via AgentScopePermissionSeed; humans receive credential.manage.self in
// SelfServicePermissions (dual-scheme credential surface).
// GroupsByPrefix / Prefix (task 206): derived from All's first dotted segment — not a second
// catalog. SPA list chips and the role-detail parent checkboxes consume this. Protected-core
// UI lock is Administrator + prefix "admin". That set must equal RolePermissionSeed.AdminPermissions
// (pinned in set-role-permissions-tests); contracts cannot reference the application seed.
// Server still enforces ProtectedCoreConflict.
// Task 225: settings.read stays self-service (personal /Settings + GetSiteSettings for passkey
// prompt and Link Microsoft 365). settings.write stays the site-policy write id (Administrator
// seed, not Member) and gates /Admin/Authentication plus UpdateSiteSettings, and /Admin/AI plus
// UpdateAssistantName and UpdateAiByokMode. Not renamed into
// admin.* — SettingsRead is not an admin permission, and moving write-only would require a
// role_permissions data migration plus a catalog break. Protected-core remains prefix admin
// (roles/principals lockout). Stripping settings.write disables the editor; it does not lock
// out Admin. The Admin nav category (admin.access) is the audience lock.
// Task 314: admin.feedback.read / admin.feedback.manage follow the same read/manage split and,
// being admin.*, join Administrator's protected core. Operator does not receive them.
// Task 328: admin.profiles.read gates other users' profile fields (email is PII) in ListPrincipals and
// GetPrincipal. It is separate from admin.principals.read so seeing who exists does not imply
// seeing their personal data; being admin.*, it is protected core and Administrator-only by seed.
// Task 378: feedback.read / feedback.note / feedback.severity / feedback.status are the agent
// triage ids. They are not admin.*, so they are not protected core. admin.feedback.read and
// admin.feedback.manage stay for the SPA admin gate and for ReplyToFeedback. feedback.file.self
// stays off the agent scope list.
// ProfileWrite: Update own progressive profile (display name, email, prefs). Never a register/session gate.
// IsProtectedCore: Administrator core admin.* grants cannot be stripped. Missing cores stay addable
// so a damaged bundle can be repaired from the SPA.
#endregion

namespace TimeWarp.Architecture.Features;

public static class PermissionIds
{
  public const string ClaimType = "permission";

  public const string AdminAccess = "admin.access";
  public const string AdminRolesRead = "admin.roles.read";
  public const string AdminRolesManage = "admin.roles.manage";
  public const string AdminPrincipalsRead = "admin.principals.read";
  public const string AdminPrincipalsManage = "admin.principals.manage";
  public const string AdminProfilesRead = "admin.profiles.read";
  public const string AdminFeedbackRead = "admin.feedback.read";
  public const string AdminFeedbackManage = "admin.feedback.manage";
  public const string AdminJobsRead = "admin.jobs.read";
  public const string AdminJobsManage = "admin.jobs.manage";
  public const string DeveloperAccess = "developer.access";
  public const string DeveloperClaimsRead = "developer.claims.read";
  public const string ProfileRead = "profile.read";
  public const string ProfileWrite = "profile.write";
  public const string SettingsRead = "settings.read";
  public const string SettingsWrite = "settings.write";
  public const string AgentLinkManageSelf = "agent-link.manage.self";
  public const string IdentityRead = "identity.read";
  public const string CredentialManageSelf = "credential.manage.self";
  public const string DemoInvoke = "demo.invoke";
  public const string FeedbackFileSelf = "feedback.file.self";
  public const string FeedbackRead = "feedback.read";
  public const string FeedbackNote = "feedback.note";
  public const string FeedbackSeverity = "feedback.severity";
  public const string FeedbackStatus = "feedback.status";

  [Description("All product permission ids (stable catalog order).")]
  public static IReadOnlyList<string> All { get; } =
  [
    AdminAccess,
    AdminRolesRead,
    AdminRolesManage,
    AdminPrincipalsRead,
    AdminPrincipalsManage,
    AdminProfilesRead,
    AdminFeedbackRead,
    AdminFeedbackManage,
    AdminJobsRead,
    AdminJobsManage,
    DeveloperAccess,
    DeveloperClaimsRead,
    ProfileRead,
    ProfileWrite,
    SettingsRead,
    SettingsWrite,
    AgentLinkManageSelf,
    IdentityRead,
    CredentialManageSelf,
    DemoInvoke,
    FeedbackFileSelf,
    FeedbackRead,
    FeedbackNote,
    FeedbackSeverity,
    FeedbackStatus,
  ];

  [Description("Catalog grouped by first dotted segment (admin, developer, …), preserving All order. Derived — not a second permission SSOT.")]
  public static IReadOnlyList<PermissionGroup> GroupsByPrefix { get; } = BuildGroupsByPrefix();

  public static string Prefix(string permissionId)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(permissionId);
    int dot = permissionId.IndexOf('.', StringComparison.Ordinal);
    return dot < 0 ? permissionId : permissionId[..dot];
  }

  public static IReadOnlyList<string> PrefixesOf(IEnumerable<string> permissionIds)
  {
    ArgumentNullException.ThrowIfNull(permissionIds);
    return
    [
      .. permissionIds
        .Select(Prefix)
        .Distinct(StringComparer.Ordinal)
        .OrderBy(static prefix => prefix, StringComparer.Ordinal)
    ];
  }

  public static bool IsProtectedCore(RoleId roleId, string permissionId)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(permissionId);
    return roleId == RoleIds.AdministratorRoleId
      && Prefix(permissionId).Equals("admin", StringComparison.Ordinal);
  }

  public static bool IsProtectedCoreLocked(RoleId roleId, string permissionId, bool isSelected) =>
    isSelected && IsProtectedCore(roleId, permissionId);

  public readonly record struct PermissionGroup(string Prefix, IReadOnlyList<string> PermissionIds)
  {
    public bool? CheckStateFor(IReadOnlyCollection<string> selected)
    {
      ArgumentNullException.ThrowIfNull(selected);
      int count = 0;
      foreach (string permissionId in PermissionIds)
      {
        if (selected.Contains(permissionId))
        {
          count++;
        }
      }

      if (count == 0)
      {
        return false;
      }

      if (count == PermissionIds.Count)
      {
        return true;
      }

      return null;
    }
  }

  private static List<PermissionGroup> BuildGroupsByPrefix()
  {
    List<PermissionGroup> groups = [];
    foreach (IGrouping<string, string> grouping in All.GroupBy(Prefix, StringComparer.Ordinal))
    {
      groups.Add(new PermissionGroup(grouping.Key, [.. grouping]));
    }

    return groups;
  }
}
