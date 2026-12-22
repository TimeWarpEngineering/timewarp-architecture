#region Purpose
// SetGrantActionSet: the human sets, changes, or clears what a linked agent may do for them.
#endregion

#region Design
// Task 409. The page dispatches AgentLinksState.SetGrant(linkId, all, ids, expiresAt). On success
// the matching row takes the grant the server stored (the server normalizes the ids), so the page
// shows what is in force, and a success toast says the change applies to the agent's next request.
#endregion

namespace TimeWarp.Architecture.Features.AgentLinks;

using static SetAgentHumanLinkGrant;

partial class AgentLinksState
{
  public const string GrantSavedTitle = "Grant saved.";
  public const string GrantSavedBody = "The agent's next request uses the new grant.";

  internal static class SetGrantActionSet
  {
    [TrackAction]
    internal sealed class Action : IBaseAction
    {
      public AgentHumanLinkId AgentHumanLinkId { get; }
      public bool GrantsAllPermissions { get; }
      public IReadOnlyList<string> GrantedPermissionIds { get; }
      public DateTimeOffset? GrantExpiresAt { get; }

      public Action(
        AgentHumanLinkId agentHumanLinkId,
        bool grantsAllPermissions,
        IReadOnlyList<string> grantedPermissionIds,
        DateTimeOffset? grantExpiresAt)
      {
        AgentHumanLinkId = agentHumanLinkId;
        GrantsAllPermissions = grantsAllPermissions;
        GrantedPermissionIds = grantedPermissionIds;
        GrantExpiresAt = grantExpiresAt;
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
        command.GrantsAllPermissions = action.GrantsAllPermissions;
        command.GrantedPermissionIds = action.GrantsAllPermissions ? [] : [.. action.GrantedPermissionIds];
        command.GrantExpiresAt = action.GrantExpiresAt;
        return Task.FromResult<Command?>(command);
      }

      protected override async Task HandleSuccess(Response response, CancellationToken cancellationToken)
      {
        AgentLinksState.Items =
        [
          .. AgentLinksState.Items.Select(linkSummary =>
            linkSummary.AgentHumanLinkId == response.AgentHumanLinkId
              ? new ListAgentHumanLinks.LinkSummary(
                linkSummary.AgentHumanLinkId,
                linkSummary.AgentPrincipalId,
                linkSummary.HumanPrincipalId,
                linkSummary.Status,
                response.GrantsAllPermissions,
                response.GrantedPermissionIds,
                response.GrantExpiresAt,
                linkSummary.LastDelegatedUseAt)
              : linkSummary)
        ];

        await Publisher.Publish(
          new OutcomeNotification(MessageBarIntent.Success, GrantSavedTitle, GrantSavedBody),
          cancellationToken);
      }
    }
  }
}
