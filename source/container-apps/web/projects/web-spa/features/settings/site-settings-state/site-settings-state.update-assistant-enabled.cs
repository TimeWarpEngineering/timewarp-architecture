#region Purpose
// UpdateAssistantEnabled: turns the in-app assistant (the Ask panel) on or off for everyone.
#endregion

#region Design
// Task 635. The action carries the Command (the switch and Version). Every problem, including a
// 409, goes to the shell region via DefaultApiHandler's ProblemDetailsNotification.
// AssistantEnabledSaveFailed is the page-facing flag, separate from the other save flags. Success
// replaces the switch and Version on the stored response and publishes "Assistant turned on." or
// "Assistant turned off.". AgentSurfaceState.AssistantIdentityRefreshHandler then reloads the
// public identity, so the Ask button and the Ctrl-K row follow at once, whoever saved. The action
// is agent-visible (Admin → AI declares it), the same as the other AI page writes.
#endregion

namespace TimeWarp.Architecture.Features.Settings;

using static UpdateAssistantEnabled;

partial class SiteSettingsState
{
  public static class UpdateAssistantEnabledActionSet
  {
    [CatalogAction
    (
      Description = "Turn the in-app assistant (the Ask panel) on or off for everyone, which shows or hides Ask on every page.",
      Permissions = [PermissionIds.SettingsWrite],
      Visibility = ActionVisibility.Agent
    )]
    [TrackAction]
    public sealed class Action : IBaseAction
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
        SiteSettingsState.AssistantEnabledSaveFailed = false;
        SiteSettingsState.ReviseSiteSettings(assistantEnabled: response.AssistantEnabled, version: response.Version);
        await Publisher.Publish
        (
          new OutcomeNotification(MessageBarIntent.Success, response.AssistantEnabled ? "Assistant turned on." : "Assistant turned off."),
          cancellationToken
        );
      }

      protected override Task HandleError(SharedProblemDetails problem, CancellationToken cancellationToken)
      {
        SiteSettingsState.AssistantEnabledSaveFailed = true;
        return base.HandleError(problem, cancellationToken);
      }
    }
  }
}
