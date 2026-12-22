#region Purpose
// DenyActionSet: human denies a pending link then updates the cached row status.
#endregion

#region Design
// Mirror of ApproveActionSet with DenyAgentHumanLink.
#endregion

namespace TimeWarp.Architecture.Features.AgentLinks;

using static DenyAgentHumanLink;

partial class AgentLinksState
{
  internal static class DenyActionSet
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
