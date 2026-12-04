#region Purpose
// Agent scope → permission bundle map (parallel to RolePermissionSeed for human roles).
#endregion

#region Design
// Task 182-006: agent-token grants come ONLY from scopes on the presented bearer token, expanded
// via this seed — never from human role membership or IRolePermissionStore. Keys are
// TimeWarp.Identity.AgentScopes string constants; values are PermissionIds bundles (no admin.*).
// Expand unions known scopes, ignores unknown, orders by PermissionIds.All for stable session/
// test output. Invariant (pinned by tests): map values ∩ RolePermissionSeed.AdminPermissions is
// empty so no agent token can hold admin.* via scope seed alone.
// identity:read also expands AgentLinkManageSelf (task 205): requesting/listing a human link and
// fetching humanUx is the agent's identity graph, not credential material. A dedicated
// human-link:manage AgentScope is deferred until a caller needs identity:read without linking.
// Task 378: each feedback scope expands to exactly one feedback.* permission. None of them is
// admin.*, so a triage token does not gain ReplyToFeedback or profile names.
// Platform cluster — same consumers as PermissionIds / PermissionEvaluator without TWA0009.
// DefaultGrants: Scope → permission ids. Keys cover every All entry so issuance and evaluation
// never invent missing product scopes.
#endregion

namespace TimeWarp.Architecture.Authorization;

using TimeWarp.Architecture.Features;

using TimeWarp.Identity;

public static class AgentScopePermissionSeed
{
  public static IReadOnlyDictionary<string, IReadOnlyList<string>> DefaultGrants { get; } =
    new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal)
    {
      [AgentScopes.IdentityRead] =
      [
        PermissionIds.IdentityRead,
        PermissionIds.AgentLinkManageSelf,
      ],
      [AgentScopes.CredentialManage] =
      [
        PermissionIds.CredentialManageSelf,
      ],
      [AgentScopes.DemoInvoke] =
      [
        PermissionIds.DemoInvoke,
      ],
      [AgentScopes.FeedbackRead] =
      [
        PermissionIds.FeedbackRead,
      ],
      [AgentScopes.FeedbackNote] =
      [
        PermissionIds.FeedbackNote,
      ],
      [AgentScopes.FeedbackSeverity] =
      [
        PermissionIds.FeedbackSeverity,
      ],
      [AgentScopes.FeedbackStatus] =
      [
        PermissionIds.FeedbackStatus,
      ],
    };

  public static IReadOnlyList<string> Expand(IEnumerable<string> scopes)
  {
    ArgumentNullException.ThrowIfNull(scopes);

    HashSet<string> granted = [with(StringComparer.Ordinal)];
    foreach (string scope in scopes)
    {
      if (string.IsNullOrWhiteSpace(scope))
      {
        continue;
      }

      if (DefaultGrants.TryGetValue(scope, out IReadOnlyList<string>? permissions))
      {
        foreach (string permissionId in permissions)
        {
          granted.Add(permissionId);
        }
      }
    }

    if (granted.Count == 0)
    {
      return Array.Empty<string>();
    }

    List<string> ordered = [];
    foreach (string catalogId in PermissionIds.All)
    {
      if (granted.Remove(catalogId))
      {
        ordered.Add(catalogId);
      }
    }

    if (granted.Count > 0)
    {
      ordered.AddRange(granted.OrderBy(static id => id, StringComparer.Ordinal));
    }

    return ordered;
  }
}
