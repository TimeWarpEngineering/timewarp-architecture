#region Purpose
// UpdateAssistantScopeInstructions: persists the scope text Ask adds on the host or site key.
#endregion

#region Design
// The action carries the Command (text and Version). Every problem, including a 409, goes to the
// shell region via DefaultApiHandler's ProblemDetailsNotification.
// The page accepts the stored response only on ApiOutcome.Succeeded.
#endregion

namespace TimeWarp.Architecture.Features.Settings;

using static UpdateAssistantScopeInstructions;

partial class SiteSettingsState
{
  public static class UpdateAssistantScopeInstructionsActionSet
  {
    [CatalogAction
    (
      Description = "Set the scope text Ask adds on the host or site key, where an empty text means the built-in default.",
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
        SiteSettingsState.ReviseSiteSettings(scopeInstructions: response.ScopeInstructions, version: response.Version);
        await Publisher.Publish
        (
          new OutcomeNotification(MessageBarIntent.Success, "Scope text saved."),
          cancellationToken
        );
      }
    }
  }
}
