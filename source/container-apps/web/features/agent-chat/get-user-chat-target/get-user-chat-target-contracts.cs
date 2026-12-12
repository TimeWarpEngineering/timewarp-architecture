#region Purpose
// Profile read of the signed-in user's chat target status. The key is not in the response.
#endregion

#region Design
// profile.read. Identity-session and mock-identity-session only. The server derives the user.
// Visible is false when the site mode is Off, and then Suffix is null. The mock factory is a
// hidden status so an offline Profile does not offer a key the app will not use.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.ProfileRead,
  AuthenticationSchemes = AuthenticationSchemeNames.IdentitySession + "," + AuthenticationSchemeNames.MockIdentitySession
)]
public static partial class GetUserChatTarget
{
  [ApiRoute("api/users/current/chat-target", HttpVerb.Get)]
  [NotAggregate("Grouped under profile for hosts; the status reads the protected secret row (UserChatTarget), not Profile state.")]
  [Operation
  (
    "user-chat-target.get",
    Description = "Read whether the current user's chat target is configured.",
    Details = "No parameters. The caller is the authenticated user.",
    Group = "profile"
  )]
  public sealed partial class Query : IApiRequest, IQuery<OneOf<Response, SharedProblemDetails>>;

  [Description("Status only. No key.")]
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

  public sealed class Validator : AbstractValidator<Query>;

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
