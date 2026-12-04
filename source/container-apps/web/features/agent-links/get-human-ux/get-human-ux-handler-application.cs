#region Purpose
// Server-side handler: build the portable humanUx document for an approved agent-owned link.
#endregion

#region Design
// Human chrome comes from TimeWarp.Identity.Principal.DisplayName (other assembly — free under
// TWA0009), not Features.Profiles — email/prefs stay on the profile slice. Missing display name
// yields Human = null. Paid handlers never call IAgentHumanLinkStore.
#endregion

namespace TimeWarp.Architecture.Features.AgentLinks.Application;

using static TimeWarp.Architecture.Features.AgentLinks.GetHumanUx;

public sealed class GetHumanUx
{
  public sealed class Handler : IRequestHandler<Query, OneOf<Response, SharedProblemDetails>>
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
      Query query,
      CancellationToken cancellationToken)
    {
      PrincipalId? callerPrincipalId = await CurrentPrincipalAccessor.GetCurrentPrincipalIdAsync(cancellationToken).ConfigureAwait(false);
      if (callerPrincipalId is null)
      {
        return AgentLinkProblems.Unauthenticated();
      }

      var agentHumanLinkId = AgentHumanLinkId.From(query.LinkId);
      AgentHumanLink? agentHumanLink = await AgentHumanLinkStore.FindAsync(agentHumanLinkId, cancellationToken).ConfigureAwait(false);
      if (agentHumanLink is null)
      {
        return AgentLinkProblems.NotFound();
      }

      if (agentHumanLink.AgentPrincipalId != callerPrincipalId.Value.Value)
      {
        return AgentLinkProblems.Forbidden("This link belongs to a different agent.");
      }

      if (agentHumanLink.AgentHumanLinkStatus != AgentHumanLinkStatus.Approved)
      {
        return AgentLinkProblems.NotApproved();
      }

      HumanUxHuman? humanUxHuman = null;
      Principal? humanPrincipal = await PrincipalStore.GetPrincipalAsync(
        PrincipalId.From(agentHumanLink.HumanPrincipalId),
        cancellationToken).ConfigureAwait(false);
      if (humanPrincipal?.DisplayName is string displayName && displayName.Length > 0)
      {
        humanUxHuman = new HumanUxHuman(displayName, email: null);
      }

      return new Response(
        title: "Linked human",
        summary: "Present this to your operator. Paid service does not require a linked human — this payload is optional chrome for agents that have one.",
        humanUxLink: new HumanUxLink(
          agentHumanLink.Id.Value,
          agentHumanLink.AgentHumanLinkStatus.ToString(),
          agentHumanLink.AgentPrincipalId,
          agentHumanLink.HumanPrincipalId),
        humanUxHuman: humanUxHuman,
        actions:
        [
          new HumanUxAction("open-profile", "Open profile", "/Profile"),
          new HumanUxAction("open-links", "Manage agent links", "/AgentLinks")
        ]);
    }
  }
}
