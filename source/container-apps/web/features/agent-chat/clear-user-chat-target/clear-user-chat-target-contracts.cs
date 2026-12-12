#region Purpose
// Profile clear of the signed-in user's chat target. There is no request body and no key in the response.
#endregion

#region Design
// DELETE is safe to retry: a second call leaves the row gone. IIdempotentCommand. The site mode
// Off refuses the clear so a hidden section cannot be cleared by a stale client. profile.write.
// No agent-token scheme.
// [Destructive] (task 483): the SPA asks before it sends this (ConfirmAsync), so the transports carry the
// same destructive hint; TWA0044 keeps the two in agreement.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.ProfileWrite,
  AuthenticationSchemes = AuthenticationSchemeNames.IdentitySession + "," + AuthenticationSchemeNames.MockIdentitySession
)]
public static partial class ClearUserChatTarget
{
  [ApiRoute("api/users/current/chat-target", HttpVerb.Delete)]
  [NotAggregate("Grouped under profile for hosts; the key is a protected secret row (UserChatTarget), not Profile state.")]
  [Destructive]
  [Operation
  (
    "user-chat-target.clear",
    Description = "Clear the current user's chat target.",
    Details = "No body. The caller is the authenticated user.",
    Group = "profile"
  )]
  public sealed partial class Command : IApiRequest, IIdempotentCommand<OneOf<Response, SharedProblemDetails>>;

  [Description("Status after the clear. No key.")]
  public sealed class Response : UserChatTargetStatus
  {
    public Response(
      bool visible,
      AiByokMode aiByokMode,
      bool configured,
      bool needsReplacement,
      bool canChange,
      bool storageAvailable,
      bool supersededByHost,
      string? suffix,
      string? endpoint,
      string? model,
      string? hostEndpoint = null,
      string? hostModel = null)
      : base(visible, aiByokMode, configured, needsReplacement, canChange, storageAvailable, supersededByHost, suffix, endpoint, model, hostEndpoint, hostModel)
    {
    }
  }

  public sealed class Validator : AbstractValidator<Command>;

  public static MockResponseFactory<Response> GetMockResponseFactory() =>
    static _ => new Response(
      visible: false,
      aiByokMode: AiByokMode.Allow,
      configured: false,
      needsReplacement: false,
      canChange: false,
      storageAvailable: false,
      supersededByHost: false,
      suffix: null,
      endpoint: null,
      model: null);
}
