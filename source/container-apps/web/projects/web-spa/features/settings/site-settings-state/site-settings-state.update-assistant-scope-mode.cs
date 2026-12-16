#region Purpose
// UpdateAssistantScopeMode: persists whether Ask on the host or site key answers only about this app.
#endregion

#region Design
// The action carries the Command (mode and Version). Every problem, including a 409, goes to the
// shell region via DefaultApiHandler's ProblemDetailsNotification. AssistantScopeModeSaveFailed is
// the page-facing flag so the AI page keeps the draft instead of reloading it. It is separate from
// the other save flags. Success replaces the mode and Version on the stored response and
// publishes "Answer scope saved." (task 620).
#endregion

namespace TimeWarp.Architecture.Features.Settings;

using static UpdateAssistantScopeMode;

partial class SiteSettingsState
{
  public static class UpdateAssistantScopeModeActionSet
  {
    [CatalogAction
    (
      Description = "Choose whether Ask on the host or site key answers only about this app (InstructionsOnly) or answers anything (Off).",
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
        SiteSettingsState.AssistantScopeModeSaveFailed = false;
        SiteSettingsState.ReviseSiteSettings(assistantScopeMode: response.AssistantScopeMode, version: response.Version);
        await Publisher.Publish
        (
          new OutcomeNotification(MessageBarIntent.Success, "Answer scope saved."),
          cancellationToken
        );
      }

      protected override Task HandleError(SharedProblemDetails problem, CancellationToken cancellationToken)
      {
        SiteSettingsState.AssistantScopeModeSaveFailed = true;
        return base.HandleError(problem, cancellationToken);
      }
    }
  }
}
