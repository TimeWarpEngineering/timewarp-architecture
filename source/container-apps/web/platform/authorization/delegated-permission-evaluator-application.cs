#region Purpose
// Permissions of a delegated request: the subject's current permissions, limited by the live
// grant, minus the never-delegable set.
#endregion

#region Design
// Task 409. Composes the existing IPermissionEvaluator (the subject expanded as a human session,
// so a role or permission the human loses is gone on the next request) with the live grant from
// IAgentDelegationSource and DelegationRules.Effective. Nothing here is cached: every call
// re-reads both, which is what makes a lost right, a changed grant, an expiry, or a revoke take
// effect on the next request.
// The delegation must still match the token: same id, same actor, same subject. A mismatch or a
// missing delegation yields no permissions (fail closed). The agent's own token scopes are not
// added: a delegated token acts only with the human's authority; the agent uses an ordinary token
// for its own identity calls.
// Not a second IPermissionEvaluator: that port's (principal, scheme) shape stays the PDP seam,
// and this class only narrows what it returns.
#endregion

namespace TimeWarp.Architecture.Authorization;

public sealed class DelegatedPermissionEvaluator
{
  private readonly IPermissionEvaluator PermissionEvaluator;
  private readonly IAgentDelegationSource AgentDelegationSource;

  public DelegatedPermissionEvaluator(
    IPermissionEvaluator permissionEvaluator,
    IAgentDelegationSource agentDelegationSource)
  {
    PermissionEvaluator = permissionEvaluator ?? throw new ArgumentNullException(nameof(permissionEvaluator));
    AgentDelegationSource = agentDelegationSource ?? throw new ArgumentNullException(nameof(agentDelegationSource));
  }

  public async Task<IReadOnlyList<string>> GetPermissionsAsync(
    PrincipalId actorPrincipalId,
    PrincipalId subjectPrincipalId,
    DelegationId delegationId,
    CancellationToken cancellationToken = default)
  {
    AgentDelegation? agentDelegation =
      await AgentDelegationSource.GetActiveAsync(delegationId, cancellationToken).ConfigureAwait(false);
    if (agentDelegation is null
      || agentDelegation.ActorPrincipalId != actorPrincipalId
      || agentDelegation.SubjectPrincipalId != subjectPrincipalId)
    {
      return Array.Empty<string>();
    }

    IReadOnlyList<string> subjectPermissionIds = await PermissionEvaluator
      .GetPermissionsAsync(subjectPrincipalId, AuthenticationSchemeNames.IdentitySession, cancellationToken)
      .ConfigureAwait(false);

    return DelegationRules.Effective(
      subjectPermissionIds,
      agentDelegation.AllPermissions,
      agentDelegation.GrantedPermissionIds);
  }

  public async Task<bool> HasPermissionAsync(
    PrincipalId actorPrincipalId,
    PrincipalId subjectPrincipalId,
    DelegationId delegationId,
    string permissionId,
    CancellationToken cancellationToken = default)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(permissionId);
    IReadOnlyList<string> permissionIds =
      await GetPermissionsAsync(actorPrincipalId, subjectPrincipalId, delegationId, cancellationToken).ConfigureAwait(false);
    return permissionIds.Contains(permissionId, StringComparer.Ordinal);
  }
}
