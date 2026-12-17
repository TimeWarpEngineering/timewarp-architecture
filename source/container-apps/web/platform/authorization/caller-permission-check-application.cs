#region Purpose
// "Does the caller of this request hold this permission?" for a handler that decides access
// itself (cross-owner reads, PII gates), with the same answer the route policy would give.
#endregion

#region Design
// Task 409 review M1. Handlers that check a permission in code used to pick the scheme
// themselves: an agent caller (IAgentPermissionScopeSource returns its scopes) on the agent-token
// scheme, anyone else on the human session schemes. A delegated caller fell into the second
// branch, so the human's roles answered and the grant was skipped. This class is the one place
// that picks: a delegated caller goes to DelegatedPermissionEvaluator (the subject's current
// permissions ∩ the live grant − DelegationRules.NeverDelegable), an ordinary agent caller to
// its own scopes on the agent-token scheme (a human role on the same principal never counts,
// task 378 review M1), and a human session to identity-session or mock-identity-session, which
// expand roles the same way. No caller is false. PermissionRequirementHandler makes the same
// split from the ClaimsPrincipal it is given; this class reads the caller port, so host-free
// handler tests fake one accessor instead of a ClaimsPrincipal.
// Not cached: a handler that asks twice gets two evaluations, which is what keeps a revoke or a
// changed grant effective on the next question. Scoped, same lifetime as its dependencies.
#endregion

namespace TimeWarp.Architecture.Authorization;

public sealed class CallerPermissionCheck
{
  private readonly ICurrentPrincipalAccessor CurrentPrincipalAccessor;
  private readonly IPermissionEvaluator PermissionEvaluator;
  private readonly IAgentPermissionScopeSource AgentPermissionScopeSource;
  private readonly DelegatedPermissionEvaluator DelegatedPermissionEvaluator;

  public CallerPermissionCheck(
    ICurrentPrincipalAccessor currentPrincipalAccessor,
    IPermissionEvaluator permissionEvaluator,
    IAgentPermissionScopeSource agentPermissionScopeSource,
    DelegatedPermissionEvaluator delegatedPermissionEvaluator)
  {
    CurrentPrincipalAccessor = currentPrincipalAccessor
      ?? throw new ArgumentNullException(nameof(currentPrincipalAccessor));
    PermissionEvaluator = permissionEvaluator
      ?? throw new ArgumentNullException(nameof(permissionEvaluator));
    AgentPermissionScopeSource = agentPermissionScopeSource
      ?? throw new ArgumentNullException(nameof(agentPermissionScopeSource));
    DelegatedPermissionEvaluator = delegatedPermissionEvaluator
      ?? throw new ArgumentNullException(nameof(delegatedPermissionEvaluator));
  }

  public async Task<bool> HasAsync(string permissionId, CancellationToken cancellationToken)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(permissionId);
    CurrentCaller? currentCaller = await CurrentPrincipalAccessor
      .GetCurrentCallerAsync(cancellationToken)
      .ConfigureAwait(false);
    return currentCaller is not null
      && await HasAsync(currentCaller, permissionId, cancellationToken).ConfigureAwait(false);
  }

  public async Task<bool> HasAnyAsync(IReadOnlyList<string> permissionIds, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(permissionIds);
    CurrentCaller? currentCaller = await CurrentPrincipalAccessor
      .GetCurrentCallerAsync(cancellationToken)
      .ConfigureAwait(false);
    if (currentCaller is null)
    {
      return false;
    }

    foreach (string permissionId in permissionIds)
    {
      if (await HasAsync(currentCaller, permissionId, cancellationToken).ConfigureAwait(false))
      {
        return true;
      }
    }

    return false;
  }

  private async Task<bool> HasAsync(CurrentCaller currentCaller, string permissionId, CancellationToken cancellationToken)
  {
    if (currentCaller.DelegationId is { } delegationId)
    {
      return await DelegatedPermissionEvaluator
        .HasPermissionAsync(
          currentCaller.ActorPrincipalId,
          currentCaller.SubjectPrincipalId,
          delegationId,
          permissionId,
          cancellationToken)
        .ConfigureAwait(false);
    }

    PrincipalId principalId = currentCaller.ActorPrincipalId;
    if (AgentPermissionScopeSource.GetHeldScopesFor(principalId) is not null)
    {
      return await PermissionEvaluator
        .HasPermissionAsync(principalId, AuthenticationSchemeNames.AgentToken, permissionId, cancellationToken)
        .ConfigureAwait(false);
    }

    return await PermissionEvaluator
        .HasPermissionAsync(principalId, AuthenticationSchemeNames.IdentitySession, permissionId, cancellationToken)
        .ConfigureAwait(false)
      || await PermissionEvaluator
        .HasPermissionAsync(principalId, AuthenticationSchemeNames.MockIdentitySession, permissionId, cancellationToken)
        .ConfigureAwait(false);
  }
}
