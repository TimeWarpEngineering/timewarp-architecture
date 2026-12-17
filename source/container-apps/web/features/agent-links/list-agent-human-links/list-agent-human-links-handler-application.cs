#region Purpose
// Server-side handler: list agent-human links for the authenticated caller.
#endregion

#region Design
// IDOR rule: principal id comes only from ICurrentPrincipalAccessor. Both agent and human
// callers see rows where they are a party.
#endregion

namespace TimeWarp.Architecture.Features.AgentLinks.Application;

using static TimeWarp.Architecture.Features.AgentLinks.ListAgentHumanLinks;

public sealed class ListAgentHumanLinks
{
  public sealed class Handler : IRequestHandler<Query, OneOf<Response, SharedProblemDetails>>
  {
    private readonly ICurrentPrincipalAccessor CurrentPrincipalAccessor;
    private readonly IAgentHumanLinkStore AgentHumanLinkStore;

    public Handler(
      ICurrentPrincipalAccessor currentPrincipalAccessor,
      IAgentHumanLinkStore agentHumanLinkStore)
    {
      CurrentPrincipalAccessor = currentPrincipalAccessor;
      AgentHumanLinkStore = agentHumanLinkStore;
    }

    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(
      Query query,
      CancellationToken cancellationToken)
    {
      _ = query;
      PrincipalId? callerPrincipalId = await CurrentPrincipalAccessor.GetCurrentPrincipalIdAsync(cancellationToken).ConfigureAwait(false);
      if (callerPrincipalId is null)
      {
        return AgentLinkProblems.Unauthenticated();
      }

      IReadOnlyList<AgentHumanLink> links =
        await AgentHumanLinkStore.ListByPrincipalAsync(callerPrincipalId.Value, cancellationToken).ConfigureAwait(false);

      List<LinkSummary> items = [];
      foreach (AgentHumanLink agentHumanLink in links)
      {
        items.Add(new LinkSummary(
          agentHumanLink.Id,
          agentHumanLink.AgentPrincipalId,
          agentHumanLink.HumanPrincipalId,
          agentHumanLink.AgentHumanLinkStatus.ToString(),
          agentHumanLink.GrantsAllPermissions,
          agentHumanLink.GrantedPermissionIds,
          agentHumanLink.GrantExpiresAt,
          agentHumanLink.LastDelegatedUseAt));
      }

      return new Response(items);
    }
  }
}
