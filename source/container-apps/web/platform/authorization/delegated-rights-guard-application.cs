#region Purpose
// The one place an admin rights write applies DelegationRules' self-escalation rule: a delegated
// request never changes the rights of its own actor or subject.
#endregion

#region Design
// Task 634. Every handler whose contract policy is in DelegationRules.RightsManagement and that
// changes a principal's or a role's rights calls this first, before it reads or writes a store, so
// the refusal comes back with nothing written. CheckPrincipalAsync covers a write whose target is a
// principal (roles, direct agent scopes): refused when the target is the actor or the subject.
// CheckRoleAsync covers a write on a role (permissions, agent scopes, delete): refused when the
// actor holds that role among the effective roles IEffectiveRolesResolver gives it (stored,
// kind default, bootstrap), the same answer the evaluator uses.
// Not delegated (a human session, an ordinary agent token, or no caller at all) is null, so those
// requests are unchanged: the route policy already decided them. The caller comes from
// ICurrentPrincipalAccessor.GetCurrentCallerAsync, which carries the actor, the subject, and the
// delegation id, the same port CallerPermissionCheck reads.
// DelegatedRightsReach_Given_ (delegated-rights-guard-tests.cs) fails when a rights-manage write's
// handler does not take this guard.
// Scoped, same lifetime as its dependencies; nothing is cached, so a role assigned to the actor
// counts on the next request.
#endregion

namespace TimeWarp.Architecture.Authorization;

public sealed class DelegatedRightsGuard
{
  private readonly ICurrentPrincipalAccessor CurrentPrincipalAccessor;
  private readonly IEffectiveRolesResolver EffectiveRolesResolver;

  public DelegatedRightsGuard(
    ICurrentPrincipalAccessor currentPrincipalAccessor,
    IEffectiveRolesResolver effectiveRolesResolver)
  {
    CurrentPrincipalAccessor = currentPrincipalAccessor
      ?? throw new ArgumentNullException(nameof(currentPrincipalAccessor));
    EffectiveRolesResolver = effectiveRolesResolver
      ?? throw new ArgumentNullException(nameof(effectiveRolesResolver));
  }

  public async Task<SharedProblemDetails?> CheckPrincipalAsync(
    PrincipalId targetPrincipalId,
    CancellationToken cancellationToken)
  {
    CurrentCaller? currentCaller = await DelegatedCallerAsync(cancellationToken).ConfigureAwait(false);
    if (currentCaller is null
      || !DelegationRules.IsDelegationPrincipal(
        currentCaller.ActorPrincipalId,
        currentCaller.SubjectPrincipalId,
        targetPrincipalId))
    {
      return null;
    }

    string whose = targetPrincipalId == currentCaller.ActorPrincipalId
      ? "the acting agent's own principal"
      : "the principal the agent acts for";
    return DelegationRules.SelfEscalation(
      $"An agent acting for someone cannot change the rights of {whose} ('{targetPrincipalId}'). "
      + "Make this change from a human session.");
  }

  public async Task<SharedProblemDetails?> CheckRoleAsync(RoleId targetRoleId, CancellationToken cancellationToken)
  {
    CurrentCaller? currentCaller = await DelegatedCallerAsync(cancellationToken).ConfigureAwait(false);
    if (currentCaller is null)
    {
      return null;
    }

    IReadOnlyList<RoleId> actorEffectiveRoleIds = await EffectiveRolesResolver
      .GetEffectiveRoleIdsAsync(currentCaller.ActorPrincipalId, cancellationToken)
      .ConfigureAwait(false);
    return DelegationRules.IsActorRole(actorEffectiveRoleIds, targetRoleId)
      ? DelegationRules.SelfEscalation(
        $"An agent acting for someone cannot change role '{targetRoleId}', which the agent's own principal holds. "
        + "Make this change from a human session.")
      : null;
  }

  private async Task<CurrentCaller?> DelegatedCallerAsync(CancellationToken cancellationToken)
  {
    CurrentCaller? currentCaller = await CurrentPrincipalAccessor
      .GetCurrentCallerAsync(cancellationToken)
      .ConfigureAwait(false);
    return currentCaller is { IsDelegated: true } ? currentCaller : null;
  }
}
