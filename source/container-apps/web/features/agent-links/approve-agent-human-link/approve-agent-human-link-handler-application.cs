#region Purpose
// Server-side handler: human approves a pending agent-human link they own.
#endregion

#region Design
// Caller must be PrincipalKind.Human and equal the link's HumanPrincipalId. Approve is a named
// mutation; the store persists it. Agents cannot approve their own request.
// Task 409: when the command carries a grant, it is set right after Approve and saved in the
// same UpdateAsync. A grant expiry already in the past is 400 before anything changes.
#endregion

namespace TimeWarp.Architecture.Features.AgentLinks.Application;

using static TimeWarp.Architecture.Features.AgentLinks.ApproveAgentHumanLink;

public sealed class ApproveAgentHumanLink
{
  public sealed class Handler : IRequestHandler<Command, OneOf<Response, SharedProblemDetails>>
  {
    private readonly ICurrentPrincipalAccessor CurrentPrincipalAccessor;
    private readonly IPrincipalStore PrincipalStore;
    private readonly IAgentHumanLinkStore AgentHumanLinkStore;

    public Handler(
      ICurrentPrincipalAccessor currentPrincipalAccessor,
      IPrincipalStore principalStore,
      IAgentHumanLinkStore agentHumanLinkStore)
    {
      CurrentPrincipalAccessor = currentPrincipalAccessor;
      PrincipalStore = principalStore;
      AgentHumanLinkStore = agentHumanLinkStore;
    }

    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(
      Command command,
      CancellationToken cancellationToken)
    {
      PrincipalId? callerPrincipalId = await CurrentPrincipalAccessor.GetCurrentPrincipalIdAsync(cancellationToken).ConfigureAwait(false);
      if (callerPrincipalId is null)
      {
        return AgentLinkProblems.Unauthenticated();
      }

      Principal? callerPrincipal = await PrincipalStore.GetPrincipalAsync(callerPrincipalId.Value, cancellationToken).ConfigureAwait(false);
      if (callerPrincipal is null || callerPrincipal.PrincipalKind != PrincipalKind.Human)
      {
        return AgentLinkProblems.Forbidden("Only a human principal can approve a link.");
      }

      AgentHumanLink? agentHumanLink = await AgentHumanLinkStore.FindAsync(command.AgentHumanLinkId, cancellationToken).ConfigureAwait(false);
      if (agentHumanLink is null)
      {
        return AgentLinkProblems.NotFound();
      }

      if (agentHumanLink.HumanPrincipalId != callerPrincipalId.Value)
      {
        return AgentLinkProblems.Forbidden("This link belongs to a different human.");
      }

      if (agentHumanLink.AgentHumanLinkStatus != AgentHumanLinkStatus.Pending)
      {
        return AgentLinkProblems.NotPending();
      }

      DateTimeOffset now = DateTimeOffset.UtcNow;
      if (command.GrantExpiresAt is { } grantExpiresAt && grantExpiresAt <= now)
      {
        return AgentLinkProblems.GrantExpiryInPast();
      }

      agentHumanLink.Approve();
      agentHumanLink.SetGrant(
        command.GrantsAllPermissions,
        command.GrantedPermissionIds ?? [],
        command.GrantExpiresAt,
        now);
      await AgentHumanLinkStore.UpdateAsync(agentHumanLink, cancellationToken).ConfigureAwait(false);
      return new Response(agentHumanLink.Id, agentHumanLink.AgentHumanLinkStatus.ToString());
    }
  }
}
