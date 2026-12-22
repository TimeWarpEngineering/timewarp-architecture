#region Purpose
// ApproveActionSet: human approves a pending link then refreshes the list from the response status.
#endregion

#region Design
// The page calls AgentLinksState.Approve(agentHumanLinkId). After success, the matching row's Status is
// updated locally so a second click cannot race a stale Pending button.
#endregion

namespace TimeWarp.Architecture.Features.AgentLinks;

using static ApproveAgentHumanLink;

partial class AgentLinksState
{
  internal static class ApproveActionSet
  {
    [TrackAction]
    internal sealed class Action : IBaseAction
    {
      public AgentHumanLinkId AgentHumanLinkId { get; }

      public Action(AgentHumanLinkId agentHumanLinkId)
      {
        AgentHumanLinkId = agentHumanLinkId;
      }
    }

    internal sealed class Handler : DefaultApiHandler<Action, Command, Response>
    {
      public Handler(
        IStore store,
        IWebServerApiService webServerApiService,
        ILogger<Handler> logger,
      IPublisher<ClientPipeline> publisher)
        : base(store, webServerApiService, logger, publisher)
      {
      }

      protected override Task<Command?> GetRequest(Action action, CancellationToken cancellationToken)
      {
        Command command = new();
        command.AgentHumanLinkId = action.AgentHumanLinkId;
        return Task.FromResult<Command?>(command);
      }

      protected override Task HandleSuccess(Response response, CancellationToken cancellationToken)
      {
        AgentLinksState.Items =
        [
          .. AgentLinksState.Items.Select(linkSummary =>
            linkSummary.AgentHumanLinkId == response.AgentHumanLinkId
              ? new ListAgentHumanLinks.LinkSummary(
                linkSummary.AgentHumanLinkId,
                linkSummary.AgentPrincipalId,
                linkSummary.HumanPrincipalId,
                response.Status)
              : linkSummary)
        ];
        return Task.CompletedTask;
      }
    }
  }
}
