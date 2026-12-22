#region Purpose
// HTTP endpoint that writes the stored profile avatar as raw bytes.
#endregion

#region Design
// Hand-written because the generated endpoint JSON-serializes the response. nosniff is set on
// every success. Cache-Control is private and immutable for a year when the v query equals the
// stored hash, and private no-cache otherwise. A missing avatar is the handler's 404 problem.
#endregion

namespace TimeWarp.Architecture.Features.Profiles;

internal sealed class GetProfileAvatarEndpoint
  : BaseFastEndpoint<GetProfileAvatar.Query, GetProfileAvatar.Response>
{
  public override void Configure()
  {
    Get(GetProfileAvatar.Query.RouteTemplate);
    AuthSchemes(
      AuthenticationSchemeNames.IdentitySession,
      AuthenticationSchemeNames.MockIdentitySession,
      AuthenticationSchemeNames.AgentToken);
    Policies(PermissionIds.ProfileRead);
    Description(routeHandlerBuilder => routeHandlerBuilder
      .WithTags("Profiles")
      .WithMetadata(new FileContentMetadata(ProfileAvatarRules.AllowedContentTypes)));
  }

  public override async Task HandleAsync(GetProfileAvatar.Query request, CancellationToken cancellationToken)
  {
    ISender sender = HttpContext.RequestServices.GetRequiredService<ISender>();
    OneOf<GetProfileAvatar.Response, SharedProblemDetails> oneOf =
      await sender.Send(request, cancellationToken).ConfigureAwait(false);

    await oneOf.Match<Task>(
      async response =>
      {
        string version = HttpContext.Request.Query["v"].ToString();
        bool immutable = version.Length > 0 && string.Equals(version, response.Hash, StringComparison.Ordinal);
        HttpContext.Response.StatusCode = StatusCodes.Status200OK;
        HttpContext.Response.ContentType = response.ContentType;
        HttpContext.Response.Headers.XContentTypeOptions = "nosniff";
        HttpContext.Response.Headers.CacheControl = immutable
          ? "private, max-age=31536000, immutable"
          : "private, no-cache";
        if (response.ContentStream.CanSeek)
        {
          HttpContext.Response.ContentLength = response.ContentStream.Length;
        }

        await using Stream contentStream = response.ContentStream;
        await contentStream.CopyToAsync(HttpContext.Response.Body, cancellationToken).ConfigureAwait(false);
      },
      sharedProblemDetails => SharedProblemDetailsHttp.WriteAsync(HttpContext.Response, sharedProblemDetails, cancellationToken));
  }
}
