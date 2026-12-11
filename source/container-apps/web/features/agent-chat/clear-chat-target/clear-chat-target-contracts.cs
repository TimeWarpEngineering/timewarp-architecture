#region Purpose
// Admin clear of the stored site chat target. There is no request body and no key in the response.
#endregion

#region Design
// DELETE is safe to retry: a second call leaves the row gone. IIdempotentCommand. Host
// configuration is not cleared by this command. settings.write. No agent-token scheme.
// [Destructive] (task 483): the SPA asks before it sends this (ConfirmAsync), so the transports carry the
// same destructive hint; TWA0044 keeps the two in agreement.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.SettingsWrite,
  AuthenticationSchemes = AuthenticationSchemeNames.IdentitySession + "," + AuthenticationSchemeNames.MockIdentitySession
)]
public static partial class ClearChatTarget
{
  [ApiRoute("api/admin/ai/chat-target", HttpVerb.Delete)]
  [Destructive]
  [Operation
  (
    "chat-target.clear",
    Description = "Clear the stored site chat target.",
    Details = "No body. The caller is the authenticated admin.",
    Group = "admin.ai"
  )]
  public sealed partial class Command : IApiRequest, IIdempotentCommand<OneOf<Response, SharedProblemDetails>>;

  [Description("Status after the clear. No key.")]
  public sealed class Response : ChatTargetStatus
  {
    public Response(
      bool managedByHost,
      bool configured,
      bool storageAvailable,
      bool canChange,
      bool needsReplacement,
      string? suffix,
      string? endpoint,
      string? model,
      DateTimeOffset? setAt,
      PrincipalId? setByPrincipalId,
      string setupHint)
      : base(managedByHost, configured, storageAvailable, canChange, needsReplacement, suffix, endpoint, model, setAt, setByPrincipalId, setupHint)
    {
    }
  }

  public sealed class Validator : AbstractValidator<Command>;

  public static MockResponseFactory<Response> GetMockResponseFactory() =>
    static _ => new Response(
      managedByHost: false,
      configured: false,
      storageAvailable: false,
      canChange: false,
      needsReplacement: false,
      suffix: null,
      endpoint: null,
      model: null,
      setAt: null,
      setByPrincipalId: null,
      setupHint: AiChatDefaults.DeployedSetupHint);
}
