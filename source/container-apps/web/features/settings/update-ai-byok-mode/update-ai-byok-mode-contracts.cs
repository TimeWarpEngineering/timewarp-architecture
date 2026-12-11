#region Purpose
// Authenticated write of whose chat API key Ask uses, with the same optimistic concurrency as site settings.
#endregion

#region Design
// AiByokMode stays a SiteSettings column, but it is an AI concern. A dedicated command keeps the
// AI page from round-tripping Entra policy, the passkey prompt, and the accepted-tenant list, and
// keeps an authentication save from overwriting the mode. SettingsWrite, the same policy as
// UpdateSiteSettings. Version is the concurrency token from GetSiteSettings; mismatch is 409.
// Command implements IAiByokModeDetails. CopyBeyondDetails copies Version from
// GetSiteSettings.Response. The validator composes AiByokModeDetailsValidator.
// PUT api/settings/ai-byok sits beside the assistant rename. ICommand, not IIdempotentCommand:
// a successful write advances Version, so a retry of the same body conflicts. [Operation]
// publishes the mode to CLI and MCP. The host AI:ApiKey still wins at resolve time; this
// command only stores the policy.
#endregion

namespace TimeWarp.Architecture.Features.Settings;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.SettingsWrite,
  AuthenticationSchemes = AuthenticationSchemeNames.IdentitySession + "," + AuthenticationSchemeNames.MockIdentitySession
)]
public static partial class UpdateAiByokMode
{
  [ApiRoute("api/settings/ai-byok", HttpVerb.Put)]
  [Operation
  (
    "ai-byok-mode.update",
    Description = "Choose whose chat API key Ask uses when the host has not set one.",
    Group = "admin.ai",
    Title = "Update chat key policy"
  )]
  public sealed partial class Command : IApiRequest, IAiByokModeDetails, ICommand<OneOf<Response, SharedProblemDetails>>
  {
    public AiByokMode AiByokMode { get; set; }
    [Description("Concurrency token; send back the value last read.")]
    public long Version { get; set; }

    static partial void CopyBeyondDetails(Command command, IAiByokModeDetails sourceAiByokModeDetails)
    {
      if (sourceAiByokModeDetails is GetSiteSettings.Response loadedResponse)
      {
        command.Version = loadedResponse.Version;
      }
    }
  }

  public sealed class Validator : AbstractValidator<Command>
  {
    public Validator()
    {
      RuleFor(command => command).SetValidator(new AiByokModeDetailsValidator());
      RuleFor(command => command.Version).GreaterThanOrEqualTo(0);
    }
  }

  public sealed class Response
  {
    [Description("Whose chat API key Ask uses.")]
    public AiByokMode AiByokMode { get; }
    [Description("Concurrency token; send back the value last read.")]
    public long Version { get; }

    public Response(AiByokMode aiByokMode, long version)
    {
      AiByokMode = aiByokMode;
      Version = version;
    }
  }

  public static MockResponseFactory<Response> GetMockResponseFactory() =>
    static _ => new Response(AiByokMode.Allow, 1);
}
