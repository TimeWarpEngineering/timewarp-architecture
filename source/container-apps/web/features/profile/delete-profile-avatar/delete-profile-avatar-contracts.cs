#region Purpose
// Contract for removing the signed-in user's stored profile avatar.
#endregion

#region Design
// JSON success, so [ApiEndpoint] serves it. A second delete leaves the row gone, so the
// command is idempotent. The response Avatar is the Multiavatar data URI and HasCustomAvatar
// is false. Task 409: human sessions and the agent token (SessionOrAgentToken), policy
// profile.write unchanged, so a linked agent inside a profile.write grant deletes its
// human's avatar.
#endregion

namespace TimeWarp.Architecture.Features.Profiles;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.ProfileWrite,
  AuthenticationSchemes = AuthenticationSchemeNames.SessionOrAgentToken
)]
public static partial class DeleteProfileAvatar
{
  [ApiRoute(ProfileAvatarUrls.Route, HttpVerb.Delete)]
  [Operation("profile.delete-avatar", Description = "Remove the current user's stored profile avatar.", Group = "profile")]
  [NotAggregate("Deletes the profile avatar row for the signed-in profile. The request has no Profile member.")]
  public sealed partial class Command : IApiRequest, IIdempotentCommand<OneOf<Response, SharedProblemDetails>>;

  public sealed class Validator : AbstractValidator<Command>;

  public sealed class Response : BaseResponse
  {
    [Description("Avatar data URI to show after the stored image is removed.")]
    public string Avatar { get; }

    [Description("False after the stored avatar is removed.")]
    public bool HasCustomAvatar { get; }

    public Response(string avatar, bool hasCustomAvatar)
    {
      Avatar = Guard.Against.NullOrWhiteSpace(avatar);
      HasCustomAvatar = hasCustomAvatar;
    }
  }

  public static MockResponseFactory<Response> GetMockResponseFactory() =>
    static _ => new Response("data:image/svg+xml;base64,PHN2Zw==", hasCustomAvatar: false);
}
