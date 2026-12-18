#region Purpose
// The one rule for what a linked agent may do for its human: the human's current permissions,
// limited by the grant, minus the permissions that are never delegable, and never a change to
// the rights of the actor or the subject themselves.
#endregion

#region Design
// Task 409, delegation not impersonation. Features substrate beside PermissionIds so the
// agent-links slice (grant validation), platform authorization (per-request evaluation), and the
// SPA (grant editor) read one set without TWA0009.
// NeverDelegable: credential.manage.self (the human's passkeys and keys) and
// agent-link.manage.self (approve, deny, request, revoke links and set grants). Removing
// agent-link.manage.self is also what stops chains: a delegated request can never create or
// approve a link, so an agent acting for H cannot hand H's authority onward.
// Effective is evaluated on every delegated request (never cached on the token), so a right the
// human loses or a changed grant applies to the next request. AllPermissions means "everything I
// can do": it follows the human's permissions as they change, still minus NeverDelegable.
// Output keeps the order of the subject's permission list (PermissionEvaluator already orders by
// PermissionIds.All).
// Self-escalation (task 634, Steven 2026-12-17 and 2026-12-18). Two rules bound a delegated
// request: NeverDelegable (permissions the agent never uses for its human) and the
// self-escalation rule here (rights writes the agent never makes on the delegation's own
// principals). RightsManagement names the permissions whose writes change standing rights. A
// grant may still include them, so the administrator chooses whether an agent manages other
// principals, agents and roles. What it can never change: a principal-rights write whose target is
// the actor or the subject (IsDelegationPrincipal), and a role-rights write on a role the actor
// holds (IsActorRole, over the actor's effective roles). Standing rights outlast the grant and
// survive a revoke, and the human cannot always undo a change to their own roles alone (it needs
// another admin or the bootstrap break-glass), so the grant cannot carry these writes. The refusal
// is SelfEscalation: 403 delegated_self_escalation, the same Title-as-code shape as
// unapproved_delegation. DelegatedRightsGuard (platform authorization) is the one place that
// applies it, before any write; DelegatedRightsReach_Given_ is the recurrence check.
#endregion

namespace TimeWarp.Architecture.Features;

public static class DelegationRules
{
  [Description("Permission ids a linked agent can never use for its human, whatever the grant says.")]
  public static IReadOnlyList<string> NeverDelegable { get; } =
  [
    PermissionIds.CredentialManageSelf,
    PermissionIds.AgentLinkManageSelf,
  ];

  [Description("Permission ids whose writes change a principal's or a role's standing rights.")]
  public static IReadOnlyList<string> RightsManagement { get; } =
  [
    PermissionIds.AdminRolesManage,
    PermissionIds.AdminPrincipalsManage,
  ];

  public const string SelfEscalationTitle = "delegated_self_escalation";

  public static bool IsDelegationPrincipal(
    PrincipalId actorPrincipalId,
    PrincipalId subjectPrincipalId,
    PrincipalId targetPrincipalId) =>
    targetPrincipalId == actorPrincipalId || targetPrincipalId == subjectPrincipalId;

  public static bool IsActorRole(IReadOnlyCollection<RoleId> actorEffectiveRoleIds, RoleId targetRoleId)
  {
    ArgumentNullException.ThrowIfNull(actorEffectiveRoleIds);
    return actorEffectiveRoleIds.Contains(targetRoleId);
  }

  public static SharedProblemDetails SelfEscalation(string detail) => new()
  {
    Title = SelfEscalationTitle,
    Status = 403,
    Detail = detail
  };

  public static bool IsDelegable(string permissionId)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(permissionId);
    return !NeverDelegable.Contains(permissionId, StringComparer.Ordinal);
  }

  public static IReadOnlyList<string> Effective(
    IReadOnlyList<string> subjectPermissionIds,
    bool allPermissions,
    IReadOnlyCollection<string> grantedPermissionIds)
  {
    ArgumentNullException.ThrowIfNull(subjectPermissionIds);
    ArgumentNullException.ThrowIfNull(grantedPermissionIds);

    List<string> effective = [];
    foreach (string permissionId in subjectPermissionIds)
    {
      if (string.IsNullOrWhiteSpace(permissionId) || !IsDelegable(permissionId))
      {
        continue;
      }

      if (allPermissions || grantedPermissionIds.Contains(permissionId, StringComparer.Ordinal))
      {
        effective.Add(permissionId);
      }
    }

    return effective;
  }
}
