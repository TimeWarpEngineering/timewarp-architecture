#region Purpose
// Authenticated write of whether Ask on the host or site key is kept to this app, with site-settings optimistic concurrency.
#endregion

#region Design
// The mode is a SiteSettings column, but it is an AI concern. A dedicated command keeps the AI
// page from round-tripping Entra policy and keeps the scope text a separate save.
// SettingsWrite, the same policy as UpdateAssistantName. Version is the concurrency token from
// GetSiteSettings; mismatch is 409. Command implements IAssistantScopeModeDetails.
// CopyBeyondDetails copies Version from GetSiteSettings.Response. ICommand, not
// IIdempotentCommand: a successful write advances Version, so a retry of the same body
// conflicts. [Operation] publishes the mode to CLI and MCP. The mode has no effect on a turn
// that runs on the person's own key; the relay reads the origin, not this setting, for that.
#endregion

namespace TimeWarp.Architecture.Features.Settings;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.SettingsWrite,
  AuthenticationSchemes = AuthenticationSchemeNames.IdentitySession + "," + AuthenticationSchemeNames.MockIdentitySession
)]
public static partial class UpdateAssistantScopeMode
{
  [ApiRoute("api/settings/assistant/scope-mode", HttpVerb.Put)]
  [Operation
  (
    "assistant-scope-mode.update",
    Description = "Choose whether Ask on the host or site key answers only about this app.",
    Group = "admin.ai",
    Title = "Update answer scope mode"
  )]
  public sealed partial class Command : IApiRequest, IAssistantScopeModeDetails, ICommand<OneOf<Response, SharedProblemDetails>>
  {
    public AssistantScopeMode AssistantScopeMode { get; set; }
    [Description("Concurrency token; send back the value last read.")]
    public long Version { get; set; }

    static partial void CopyBeyondDetails(Command command, IAssistantScopeModeDetails sourceAssistantScopeModeDetails)
    {
      if (sourceAssistantScopeModeDetails is GetSiteSettings.Response loadedResponse)
      {
        command.Version = loadedResponse.Version;
      }
    }
  }

  public sealed class Validator : AbstractValidator<Command>
  {
    public Validator()
    {
      RuleFor(command => command).SetValidator(new AssistantScopeModeDetailsValidator());
      RuleFor(command => command.Version).GreaterThanOrEqualTo(0);
    }
  }

  public sealed class Response
  {
    [Description("Whether Ask on the host or site key answers only about this app.")]
    public AssistantScopeMode AssistantScopeMode { get; }
    [Description("Concurrency token; send back the value last read.")]
    public long Version { get; }

    public Response(AssistantScopeMode assistantScopeMode, long version)
    {
      AssistantScopeMode = assistantScopeMode;
      Version = version;
    }
  }

  public static MockResponseFactory<Response> GetMockResponseFactory() =>
    static _ => new Response(AssistantScopeMode.InstructionsOnly, 1);
}
