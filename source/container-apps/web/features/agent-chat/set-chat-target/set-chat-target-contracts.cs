#region Purpose
// Admin write of the site xAI API key. The response does not echo the key.
#endregion

#region Design
// PUT replaces the stored key. A retry stores the same secret again, so this is
// IIdempotentCommand. The request body is the only place the key appears. Validation rejects
// empty, short, long, and whitespace so the stored suffix cannot be the whole secret. The
// handler trims. settings.write. No agent-token scheme.
// Validator: Length and whitespace. The message does not include the submitted value.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.SettingsWrite,
  AuthenticationSchemes = AuthenticationSchemeNames.IdentitySession + "," + AuthenticationSchemeNames.MockIdentitySession
)]
public static partial class SetChatTarget
{
  [ApiRoute("api/admin/ai/chat-target", HttpVerb.Put)]
  [Operation
  (
    "chat-target.set",
    Description = "Set or replace the site xAI API key.",
    Details = "The new key. It is not returned.",
    Group = "admin.ai"
  )]
  public sealed partial class Command : IApiRequest, IIdempotentCommand<OneOf<Response, SharedProblemDetails>>
  {
    [Description("The xAI API key. Required. Not stored in the response.")]
    public string ApiKey { get; set; } = null!;
  }

  [Description("Status after the write. No key.")]
  public sealed class Response : ChatTargetStatus
  {
    public Response(
      bool managedByHost,
      bool configured,
      bool storageAvailable,
      bool canChange,
      bool needsReplacement,
      string? suffix,
      DateTimeOffset? setAt,
      PrincipalId? setByPrincipalId,
      string setupHint)
      : base(managedByHost, configured, storageAvailable, canChange, needsReplacement, suffix, setAt, setByPrincipalId, setupHint)
    {
    }
  }

  public sealed class Validator : AbstractValidator<Command>
  {
    public Validator()
    {
      RuleFor(command => command.ApiKey)
        .NotEmpty()
        .Must(SiteChatTargetNames.IsAcceptable)
        .WithMessage(
          "Enter the xAI API key ("
          + SiteChatTargetNames.MinimumLength
          + " to "
          + SiteChatTargetNames.MaximumLength
          + " characters, no spaces).");
    }
  }

  public static MockResponseFactory<Response> GetMockResponseFactory() =>
    static _ => new Response(
      managedByHost: false,
      configured: false,
      storageAvailable: false,
      canChange: false,
      needsReplacement: false,
      suffix: null,
      setAt: null,
      setByPrincipalId: null,
      setupHint: AiChatDefaults.DeployedSetupHint);
}
