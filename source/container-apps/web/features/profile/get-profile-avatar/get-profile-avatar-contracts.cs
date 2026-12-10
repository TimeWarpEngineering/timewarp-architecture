#region Purpose
// Contract for reading the signed-in user's stored profile avatar as raw bytes.
#endregion

#region Design
// No [ApiEndpoint]: the generated endpoint JSON-serializes the response, and an img cannot
// read that. The hand-written endpoint writes the stream, the canonical content type, nosniff,
// and a private cache header. A missing row is 404. The hash on the response is what the
// endpoint compares to the v query.
#endregion

namespace TimeWarp.Architecture.Features.Profiles;

[EndpointAuthorize
(
  Policy = PermissionIds.ProfileRead,
  AuthenticationSchemes = AuthenticationSchemeNames.IdentitySession + "," + AuthenticationSchemeNames.MockIdentitySession
)]
public static partial class GetProfileAvatar
{
  [ApiRoute(ProfileAvatarUrls.Route, HttpVerb.Get)]
  [Operation("profile.get-avatar", Description = "Get the current user's stored profile avatar.", Group = "profile")]
  [NotAggregate("Reads the profile avatar row for the signed-in profile. The response is the image bytes.")]
  public sealed partial class Query : IApiRequest, IQuery<OneOf<Response, SharedProblemDetails>>;

  public sealed class Validator : AbstractValidator<Query>;

  public sealed class Response : BaseResponse
  {
    public Stream ContentStream { get; }

    public string ContentType { get; }

    public string Hash { get; }

    public Response(Stream contentStream, string contentType, string hash)
    {
      ContentStream = contentStream ?? throw new ArgumentNullException(nameof(contentStream));
      ContentType = Guard.Against.NullOrWhiteSpace(contentType);
      Hash = Guard.Against.NullOrWhiteSpace(hash);
    }
  }

  public static MockResponseFactory<Response> GetMockResponseFactory() =>
    static _ => new Response(Stream.Null, ProfileAvatarRules.Png, "mock");
}
