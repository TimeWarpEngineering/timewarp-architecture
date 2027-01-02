#region Purpose
// MarkAuthenticationSetupIntended: records one setup-checklist row as intended and refreshes state.
#endregion

#region Design
// Action carries the command (the item id is the route). Success replaces the checklist and
// the concurrency token on the stored site-settings response and reports whether Ask is off.
// A problem, including a row that is not on the checklist, goes to the shell region via
// DefaultApiHandler. The authentication form keeps its draft; the new version arrives through
// the revised snapshot. AssistantEnabled rides the response too (task 635): marking the
// assistant row intended turns the assistant off, and the snapshot follows.
#endregion

namespace TimeWarp.Architecture.Features.Settings;

using static MarkAuthenticationSetupIntended;

partial class SiteSettingsState
{
  internal static class MarkAuthenticationSetupIntendedActionSet
  {
    [CatalogAction
    (
      Description = "Mark one authentication setup item as the state you want.",
      Permissions = [PermissionIds.SettingsWrite],
      Visibility = ActionVisibility.Agent
    )]
    [TrackAction]
    internal sealed class Action : IBaseAction
    {
      public Action(Command command)
      {
        Command = command;
      }

      public Command Command { get; }
    }

    internal sealed class Handler : DefaultApiHandler<Action, Command, Response>
    {
      public Handler
      (
        IStore store,
        IWebServerApiService webServerApiService,
        ILogger<Handler> logger,
        IPublisher<ClientPipeline> publisher
      ) : base(store, webServerApiService, logger, publisher)
      {
      }

      protected override Task<Command?> GetRequest(Action action, CancellationToken cancellationToken)
      {
        return Task.FromResult<Command?>(action.Command);
      }

      protected override async Task HandleSuccess(Response response, CancellationToken cancellationToken)
      {
        SiteSettingsState.ReviseSiteSettings
        (
          version: response.Version,
          setupChecklist: response.SetupChecklist,
          assistantEnabled: response.AssistantEnabled
        );
        await Publisher.Publish
        (
          new OutcomeNotification(MessageBarIntent.Success, response.AssistantEnabled ? "Choice recorded." : "Choice recorded. Ask is off."),
          cancellationToken
        );
      }
    }
  }
}
