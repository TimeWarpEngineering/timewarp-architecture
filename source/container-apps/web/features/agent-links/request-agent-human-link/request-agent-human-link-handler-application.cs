#region Purpose
// Server-side handler: agent requests a pending link to an existing human principal.
#endregion

#region Design
// Caller must be PrincipalKind.Agent; target must exist and be Human. An open (Pending/Approved)
// pair is 409 so a denied link can be requested again. FindOpen then Add is still racy under
// concurrency — AddAsync unique-violation InvalidOperationException maps to AlreadyLinked, which returns 409
// so a race does not surface as 500. IPrincipalStore is identity kernel (other assembly — free
// under TWA0009).
#endregion

namespace TimeWarp.Architecture.Features.AgentLinks.Application;

using static TimeWarp.Architecture.Features.AgentLinks.RequestAgentHumanLink;

public sealed class RequestAgentHumanLink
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
      if (callerPrincipal is null || callerPrincipal.PrincipalKind != PrincipalKind.Agent)
      {
        return AgentLinkProblems.Forbidden("Only an agent principal can request a human link.");
      }

      var humanPrincipalId = PrincipalId.From(command.HumanPrincipalId);
      Principal? humanPrincipal = await PrincipalStore.GetPrincipalAsync(humanPrincipalId, cancellationToken).ConfigureAwait(false);
      if (humanPrincipal is null || humanPrincipal.PrincipalKind != PrincipalKind.Human)
      {
        return AgentLinkProblems.HumanNotFound();
      }

      AgentHumanLink? openAgentHumanLink = await AgentHumanLinkStore.FindOpenAsync(callerPrincipalId.Value, humanPrincipalId, cancellationToken).ConfigureAwait(false);
      if (openAgentHumanLink is not null)
      {
        return AgentLinkProblems.AlreadyLinked();
      }

      var agentHumanLink = AgentHumanLink.Create(callerPrincipalId.Value.Value, humanPrincipalId.Value);
      try
      {
        await AgentHumanLinkStore.AddAsync(agentHumanLink, cancellationToken).ConfigureAwait(false);
      }
      catch (InvalidOperationException)
      {
        return AgentLinkProblems.AlreadyLinked();
      }

      return new Response(agentHumanLink.Id.Value, agentHumanLink.AgentHumanLinkStatus.ToString());
    }
  }
}
