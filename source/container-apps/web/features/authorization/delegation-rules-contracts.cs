#region Purpose
// The one rule for what a linked agent may do for its human: the human's current permissions,
// limited by the grant, minus the permissions that are never delegable.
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
