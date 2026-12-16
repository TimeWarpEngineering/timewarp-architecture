#region Purpose
// Authenticated write of the Ask scope text used on the host or site key, with site-settings optimistic concurrency.
#endregion

#region Design
// A separate command from UpdateAssistantScopeMode so each AI page field saves on its own.
// SettingsWrite, Version from GetSiteSettings, 409 on mismatch. Command implements
// IAssistantScopeInstructionsDetails; CopyBeyondDetails copies Version from
// GetSiteSettings.Response. The text is stored trimmed. An empty text resets to
// ScopeInstructionsRules.Default, so Reset to default is this command with "". The response
// echoes the stored text and DefaultScopeInstructions so a caller can show what the relay sends.
// ICommand, not IIdempotentCommand: a successful write advances Version.
#endregion

namespace TimeWarp.Architecture.Features.Settings;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.SettingsWrite,
  AuthenticationSchemes = AuthenticationSchemeNames.IdentitySession + "," + AuthenticationSchemeNames.MockIdentitySession
)]
public static partial class UpdateAssistantScopeInstructions
{
  [ApiRoute("api/settings/assistant/scope-instructions", HttpVerb.Put)]
  [Operation
  (
    "assistant-scope-instructions.update",
    Description = "Set the scope text Ask adds on the host or site key. Send an empty string for the default.",
    Group = "admin.ai",
    Title = "Update answer scope text"
  )]
  public sealed partial class Command : IApiRequest, IAssistantScopeInstructionsDetails, ICommand<OneOf<Response, SharedProblemDetails>>
  {
    public string ScopeInstructions { get; set; } = "";
    [Description("Concurrency token; send back the value last read.")]
    public long Version { get; set; }

    static partial void CopyBeyondDetails(Command command, IAssistantScopeInstructionsDetails sourceAssistantScopeInstructionsDetails)
    {
      if (sourceAssistantScopeInstructionsDetails is GetSiteSettings.Response loadedResponse)
      {
        command.Version = loadedResponse.Version;
      }
    }
  }

  public sealed class Validator : AbstractValidator<Command>
  {
    public Validator()
    {
      RuleFor(command => command).SetValidator(new AssistantScopeInstructionsDetailsValidator());
      RuleFor(command => command.Version).GreaterThanOrEqualTo(0);
    }
  }

  public sealed class Response
  {
    [Description("Stored scope text. Empty means the built-in default.")]
    public string ScopeInstructions { get; }
    [Description("The built-in scope text used when the stored text is empty.")]
    public string DefaultScopeInstructions { get; }
    [Description("Concurrency token; send back the value last read.")]
    public long Version { get; }

    public Response(string scopeInstructions, long version, string? defaultScopeInstructions = null)
    {
      ScopeInstructions = Guard.Against.Null(scopeInstructions);
      DefaultScopeInstructions = defaultScopeInstructions ?? ScopeInstructionsRules.Default;
      Version = version;
    }
  }

  public static MockResponseFactory<Response> GetMockResponseFactory() =>
    static _ => new Response("", 1);
}
