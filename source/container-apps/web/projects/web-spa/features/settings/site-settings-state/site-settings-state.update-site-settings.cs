#region Purpose
// UpdateSiteSettings: persists site authentication policy via UpdateSiteSettings and refreshes state.
#endregion

#region Design
// Action carries the Command (Version included). Every problem (409 concurrency included)
// goes to the shell region via DefaultApiHandler's ProblemDetailsNotification.
// The page accepts the stored response only on ApiOutcome.Succeeded.
#endregion

namespace TimeWarp.Architecture.Features.Settings;

using static UpdateSiteSettings;

partial class SiteSettingsState
{
  public static class UpdateSiteSettingsActionSet
  {
    [CatalogAction
    (
      Description = "Save the site authentication policy settings.",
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

      protected override async Task<Command?> GetRequest(Action action, CancellationToken cancellationToken)
      {
        if (SiteSettingsState.SiteSettingsResponse is { } sourceResponse
          && action.Command.EvaluatePolicy(sourceResponse.Microsoft365Wired, sourceResponse.ConfigurationHomeTenantId.HasValue).Problem is { } reason)
        {
          await Publisher.Publish(new OutcomeNotification(MessageBarIntent.Error, reason), cancellationToken);
          return null;
        }

        return action.Command;
      }

      protected override async Task HandleSuccess(Response response, CancellationToken cancellationToken)
      {
        SiteSettingsState.ResolvedEntraAcceptedTenant = null;
        SiteSettingsState.AcceptedTenantsMessage = null;
        SiteSettingsState.ReviseSiteSettings
        (
          registrationConfirmed: response.RegistrationConfirmed,
          assistantName: response.AssistantName,
          version: response.Version,
          aiByokMode: response.AiByokMode,
          entraSignInEnabled: response.EntraSignInEnabled,
          entraAllowBootstrap: response.EntraAllowBootstrap,
          passkeyPromptMode: response.PasskeyPromptMode,
          entraTenantAcceptanceMode: response.EntraTenantAcceptanceMode,
          entraAcceptedTenants: response.EntraAcceptedTenants,
          passkeyAudience: response.PasskeyAudience,
          setupChecklist: response.SetupChecklist
        );
        await Publisher.Publish
        (
          new OutcomeNotification(MessageBarIntent.Success, "Authentication settings saved."),
          cancellationToken
        );
      }
    }
  }
}
