#region Purpose
// Authenticated write of whether the in-app assistant (the Ask panel) is offered, with site-settings optimistic concurrency.
#endregion

#region Design
// Task 635. Turning the assistant off is a runtime choice the administrator makes on Admin → AI;
// there is no template flag. A dedicated command keeps the AI page from round-tripping Entra
// policy and the other AI fields. SettingsWrite, the same policy as UpdateAssistantName. Version
// is the concurrency token from GetSiteSettings; mismatch is 409. Command implements no I*Details
// interface on purpose: the page offers a one-click toggle, not an edit form, and FormPrefill
// derives a Prefill tool for any page-listed command with one Details interface.
// ICommand, not IIdempotentCommand: a successful write advances Version, so a retry of the same
// body conflicts. [Operation] publishes the switch to CLI and MCP. Off hides the Ask button, the
// panel and the Ctrl-K Ask row, and the agent-chat endpoints answer AgentChatProblems.AssistantOff.
// Agent links, agent tokens, WebMCP, metering and agentic checkout do not read it.
// The Setup row assistant-no-chat-target's "This is intended" writes the same field through
// MarkAuthenticationSetupIntended.
#endregion

namespace TimeWarp.Architecture.Features.Settings;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.SettingsWrite,
  AuthenticationSchemes = AuthenticationSchemeNames.SessionOrAgentToken
)]
public static partial class UpdateAssistantEnabled
{
  [ApiRoute("api/settings/assistant/enabled", HttpVerb.Put)]
  [Operation
  (
    "assistant-enabled.update",
    Description = "Turn the in-app assistant (the Ask panel) on or off for everyone.",
    Group = "admin.ai",
    Title = "Turn the assistant on or off"
  )]
  public sealed partial class Command : IApiRequest, ICommand<OneOf<Response, SharedProblemDetails>>
  {
    public bool AssistantEnabled { get; set; }
    [Description("Concurrency token; send back the value last read.")]
    public long Version { get; set; }
  }

  public sealed class Validator : AbstractValidator<Command>
  {
    public Validator()
    {
      RuleFor(command => command.Version).GreaterThanOrEqualTo(0);
    }
  }

  public sealed class Response
  {
    [Description("Whether the in-app assistant (the Ask panel) is offered.")]
    public bool AssistantEnabled { get; }
    [Description("Concurrency token; send back the value last read.")]
    public long Version { get; }

    public Response(bool assistantEnabled, long version)
    {
      AssistantEnabled = assistantEnabled;
      Version = version;
    }
  }

  public static MockResponseFactory<Response> GetMockResponseFactory() =>
    static _ => new Response(true, 1);
}
