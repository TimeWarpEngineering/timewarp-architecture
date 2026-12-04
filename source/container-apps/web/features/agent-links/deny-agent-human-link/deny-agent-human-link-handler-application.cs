#region Purpose
// Server-side handler: human denies a pending agent-human link they own.
#endregion

#region Design
// Mirror of ApproveAgentHumanLink with Deny(). A later RequestAgentHumanLink for the same pair
// succeeds because FindOpen ignores Denied rows.
#endregion

namespace TimeWarp.Architecture.Features.AgentLinks.Application;

using static TimeWarp.Architecture.Features.AgentLinks.DenyAgentHumanLink;

public sealed class DenyAgentHumanLink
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
        return AgentLinkProblems.Forbidden("Only a human principal can deny a link.");
      }

      var agentHumanLinkId = AgentHumanLinkId.From(command.LinkId);
      AgentHumanLink? agentHumanLink = await AgentHumanLinkStore.FindAsync(agentHumanLinkId, cancellationToken).ConfigureAwait(false);
      if (agentHumanLink is null)
      {
        return AgentLinkProblems.NotFound();
      }

      if (agentHumanLink.HumanPrincipalId != callerPrincipalId.Value.Value)
      {
        return AgentLinkProblems.Forbidden("This link belongs to a different human.");
      }

      if (agentHumanLink.AgentHumanLinkStatus != AgentHumanLinkStatus.Pending)
      {
        return AgentLinkProblems.NotPending();
      }

      agentHumanLink.Deny();
      await AgentHumanLinkStore.UpdateAsync(agentHumanLink, cancellationToken).ConfigureAwait(false);
      return new Response(agentHumanLink.Id.Value, agentHumanLink.AgentHumanLinkStatus.ToString());
    }
  }
}
