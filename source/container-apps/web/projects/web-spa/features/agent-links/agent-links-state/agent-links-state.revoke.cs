#region Purpose
// RevokeActionSet: the linked human revokes an approved link, optionally with the agent's keys, then
// updates the cached row status and reports the outcome.
#endregion

#region Design
// Task 603. Same shape as ApproveActionSet: the page dispatches with the link id, and success
// patches the matching row's Status locally so a second click cannot race a stale Approved row.
// RevokeAgentKeys is the confirmation block's second button. The success bar names what happened
// from the response alone (RevokedAgentKeyCount above zero adds the keys line), so the handler
// keeps no per-call state. A 409, such as an agent another person also approved, reaches the shell
// region through DefaultApiHandler's problem notification.
#endregion

namespace TimeWarp.Architecture.Features.AgentLinks;

using static RevokeAgentHumanLink;

partial class AgentLinksState
{
  public const string LinkRevokedTitle = "Link revoked.";
  public const string LinkAndKeysRevokedTitle = "Link and agent keys revoked.";

  internal static class RevokeActionSet
  {
    [TrackAction]
    internal sealed class Action : IBaseAction
    {
      public AgentHumanLinkId AgentHumanLinkId { get; }
      public bool RevokeAgentKeys { get; }

      public Action(AgentHumanLinkId agentHumanLinkId, bool revokeAgentKeys)
      {
        AgentHumanLinkId = agentHumanLinkId;
        RevokeAgentKeys = revokeAgentKeys;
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
        command.RevokeAgentKeys = action.RevokeAgentKeys;
        return Task.FromResult<Command?>(command);
      }

      protected override async Task HandleSuccess(Response response, CancellationToken cancellationToken)
      {
        AgentLinksState.Items =
        [
          .. AgentLinksState.Items.Select(item =>
            item.AgentHumanLinkId == response.AgentHumanLinkId
              ? new ListAgentHumanLinks.LinkSummary(
                item.AgentHumanLinkId,
                item.AgentPrincipalId,
                item.HumanPrincipalId,
                response.Status)
              : item)
        ];

        OutcomeNotification outcomeNotification = response.RevokedAgentKeyCount > 0
          ? new OutcomeNotification(
            MessageBarIntent.Success,
            LinkAndKeysRevokedTitle,
            $"Revoked {response.RevokedAgentKeyCount} agent key(s). The agent's current tokens no longer work.")
          : new OutcomeNotification(MessageBarIntent.Success, LinkRevokedTitle);
        await Publisher.Publish(outcomeNotification, cancellationToken);
      }
    }
  }
}
