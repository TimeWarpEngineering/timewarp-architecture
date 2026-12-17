#region Purpose
// Server-side handler: the link's human sets, changes, or clears the delegation grant.
#endregion

#region Design
// Task 409. Same caller checks as Approve: an authenticated human who is the link's human. The
// caller must also be acting directly (CurrentCaller.IsDelegated false): changing a grant is
// never delegable, which the session-only route already guarantees; this is defense in depth.
// Only an approved link carries a grant (409 NotApproved otherwise). The domain normalizes the
// ids (distinct, ordered) and clears the grant when nothing is chosen.
#endregion

namespace TimeWarp.Architecture.Features.AgentLinks.Application;

using static TimeWarp.Architecture.Features.AgentLinks.SetAgentHumanLinkGrant;

public sealed class SetAgentHumanLinkGrant
{
  public sealed class Handler : IRequestHandler<Command, OneOf<Response, SharedProblemDetails>>
  {
    private readonly ICurrentPrincipalAccessor CurrentPrincipalAccessor;
    private readonly IPrincipalStore PrincipalStore;
    private readonly IAgentHumanLinkStore AgentHumanLinkStore;
    private readonly TimeProvider TimeProvider;

    public Handler(
      ICurrentPrincipalAccessor currentPrincipalAccessor,
      IPrincipalStore principalStore,
      IAgentHumanLinkStore agentHumanLinkStore,
      TimeProvider timeProvider)
    {
      CurrentPrincipalAccessor = currentPrincipalAccessor;
      PrincipalStore = principalStore;
      AgentHumanLinkStore = agentHumanLinkStore;
      TimeProvider = timeProvider;
    }

    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(
      Command command,
      CancellationToken cancellationToken)
    {
      CurrentCaller? currentCaller = await CurrentPrincipalAccessor.GetCurrentCallerAsync(cancellationToken).ConfigureAwait(false);
      if (currentCaller is null)
      {
        return AgentLinkProblems.Unauthenticated();
      }

      if (currentCaller.IsDelegated)
      {
        return AgentLinkProblems.Forbidden("A linked agent cannot change a grant.");
      }

      Principal? callerPrincipal = await PrincipalStore.GetPrincipalAsync(currentCaller.SubjectPrincipalId, cancellationToken).ConfigureAwait(false);
      if (callerPrincipal is null || callerPrincipal.PrincipalKind != PrincipalKind.Human)
      {
        return AgentLinkProblems.Forbidden("Only a human principal can set a grant.");
      }

      AgentHumanLink? agentHumanLink = await AgentHumanLinkStore.FindAsync(command.AgentHumanLinkId, cancellationToken).ConfigureAwait(false);
      if (agentHumanLink is null)
      {
        return AgentLinkProblems.NotFound();
      }

      if (agentHumanLink.HumanPrincipalId != currentCaller.SubjectPrincipalId)
      {
        return AgentLinkProblems.Forbidden("This link belongs to a different human.");
      }

      if (agentHumanLink.AgentHumanLinkStatus != AgentHumanLinkStatus.Approved)
      {
        return AgentLinkProblems.NotApprovedForGrant();
      }

      DateTimeOffset now = TimeProvider.GetUtcNow();
      if (command.GrantExpiresAt is { } grantExpiresAt && grantExpiresAt <= now)
      {
        return AgentLinkProblems.GrantExpiryInPast();
      }

      agentHumanLink.SetGrant(
        command.GrantsAllPermissions,
        command.GrantedPermissionIds ?? [],
        command.GrantExpiresAt,
        now);
      await AgentHumanLinkStore.UpdateAsync(agentHumanLink, cancellationToken).ConfigureAwait(false);
      return new Response(
        agentHumanLink.Id,
        agentHumanLink.GrantsAllPermissions,
        agentHumanLink.GrantedPermissionIds,
        agentHumanLink.GrantExpiresAt);
    }
  }
}
