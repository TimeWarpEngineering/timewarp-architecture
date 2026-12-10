#region Purpose
// Contract for replacing the signed-in user's profile avatar with a raw image body.
#endregion

#region Design
// The body is the file (IFileUploadRequest), not JSON. There is no [ApiEndpoint]: the generated
// FastEndpoint always writes JSON and cannot bind a request stream. A hand-written
// BaseFastEndpoint serves the route. The claimed Content-Type is transport metadata only.
// ProfileAvatarValidator decides the canonical type from the bytes. FileName exists because
// IFileUploadRequest requires it; the handler ignores it. The response Avatar is a root-relative
// URL with the content hash, and HasCustomAvatar is true. GetMockResponseFactory keeps mock
// mode off the store.
#endregion

namespace TimeWarp.Architecture.Features.Profiles;

[EndpointAuthorize
(
  Policy = PermissionIds.ProfileWrite,
  AuthenticationSchemes = AuthenticationSchemeNames.IdentitySession + "," + AuthenticationSchemeNames.MockIdentitySession
)]
public static partial class UploadProfileAvatar
{
  [ApiRoute(ProfileAvatarUrls.Route, HttpVerb.Put)]
  [Operation("profile.upload-avatar", Description = "Replace the current user's profile avatar.", Group = "profile")]
  [NotAggregate("Stores a profile avatar row keyed by the signed-in profile. The request is the file bytes, not a Profile member.")]
  public sealed partial class Command : IFileUploadRequest, ICommand<OneOf<Response, SharedProblemDetails>>
  {
    [Description("The image bytes.")]
    public Stream ContentStream { get; set; } = Stream.Null;

    [Description("Ignored. The media type is taken from the image header.")]
    public string FileName { get; set; } = "avatar";

    [Description("Ignored. The media type is taken from the image header.")]
    public string ContentType { get; set; } = ProfileAvatarRules.Png;
  }

  public sealed class Validator : AbstractValidator<Command>;

  public sealed class Response : BaseResponse
  {
    [Description("Root-relative URL of the stored avatar, including the content hash.")]
    public string Avatar { get; }

    [Description("True when the profile is showing a stored avatar.")]
    public bool HasCustomAvatar { get; }

    public Response(string avatar, bool hasCustomAvatar)
    {
      Avatar = Guard.Against.NullOrWhiteSpace(avatar);
      HasCustomAvatar = hasCustomAvatar;
    }
  }

  public static MockResponseFactory<Response> GetMockResponseFactory() =>
    static _ => new Response(ProfileAvatarUrls.ForHash("mock"), hasCustomAvatar: true);
}
