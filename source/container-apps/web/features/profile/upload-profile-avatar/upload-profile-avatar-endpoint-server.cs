#region Purpose
// HTTP endpoint for a raw-body profile avatar upload.
#endregion

#region Design
// Hand-written BaseFastEndpoint, not [ApiEndpoint]: the generator's success path is JSON
// and its binder cannot take the request stream. Auth matches the contract: profile.write
// on SessionOrAgentToken (task 409). A PUT request DTO accepts only application/json until
// Configure replaces that metadata. ClearDefaultAccepts deletes an Accepts() call in the
// same method, so the allow-list is added in Finally. The list is wider than the image
// allow-list so a GIF, SVG, or unlabeled body reaches ProfileAvatarValidator and comes
// back as a problem instead of an empty 415. application/json stays off that list:
// OpenApiBinaryContent refuses it on an IFileUploadRequest. AcceptsMetadata is fully
// qualified because the Microsoft.AspNetCore.Http.Metadata global using lives inside the
// postgres template region, and this endpoint ships when postgres is off. The handler
// still sniffs the bytes.
// MaxRequestBodySize is one byte over the cap, so a body that is just too large reaches
// the handler. Kestrel still stops a larger body with BadHttpRequestException; HandleAsync
// turns that 413 into application/problem+json.
#endregion

namespace TimeWarp.Architecture.Features.Profiles;

internal sealed class UploadProfileAvatarEndpoint
  : BaseFastEndpoint<UploadProfileAvatar.Command, UploadProfileAvatar.Response>
{
  public override void Configure()
  {
    Put(UploadProfileAvatar.Command.RouteTemplate);
    AuthSchemes(
      AuthenticationSchemeNames.IdentitySession,
      AuthenticationSchemeNames.MockIdentitySession,
      AuthenticationSchemeNames.AgentToken);
    Policies(PermissionIds.ProfileWrite);
    RequestBinder(new UploadProfileAvatarBinder());
    MaxRequestBodySize(ProfileAvatarRules.MaxBytes + 1L);
    Description(routeHandlerBuilder =>
    {
      string[] contentTypes = ProfileAvatarRules.UploadTransportContentTypes;
      routeHandlerBuilder.WithTags("Profiles");
      routeHandlerBuilder.WithMetadata(new FileContentMetadata(
        ContentTypes: [],
        MaxBytes: ProfileAvatarRules.MaxBytes));
      routeHandlerBuilder.ClearDefaultAccepts();
      routeHandlerBuilder.Finally(endpointBuilder =>
      {
        endpointBuilder.Metadata.Add(
          new Microsoft.AspNetCore.Http.Metadata.AcceptsMetadata(
            contentTypes,
            typeof(UploadProfileAvatar.Command)));
      });
    });
  }

  public override async Task HandleAsync(UploadProfileAvatar.Command request, CancellationToken cancellationToken)
  {
    try
    {
      await base.HandleAsync(request, cancellationToken).ConfigureAwait(false);
    }
    catch (BadHttpRequestException badHttpRequestException)
      when (badHttpRequestException.StatusCode == StatusCodes.Status413PayloadTooLarge && !HttpContext.Response.HasStarted)
    {
      await SharedProblemDetailsHttp.WriteAsync(HttpContext.Response, ProfileAvatarHttp.TooLarge(), cancellationToken)
        .ConfigureAwait(false);
    }
  }
}
