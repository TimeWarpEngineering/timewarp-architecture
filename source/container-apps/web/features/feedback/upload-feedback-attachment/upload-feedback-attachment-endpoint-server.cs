#region Purpose
// HTTP endpoint for a raw-body feedback attachment upload.
#endregion

#region Design
// Hand-written BaseFastEndpoint, not [ApiEndpoint]: the generator's success path is JSON
// and its binder cannot take the request stream. TWA0006 still sees this subclass.
// Auth matches the contract: feedback.file.self on both human session schemes.
// A POST request DTO accepts only application/json until Configure replaces that metadata.
// AddSwaggerDefaults writes that JSON entry before Configure. ClearDefaultAccepts schedules a
// convention that deletes every IAcceptsMetadata, so an Accepts() call in the same method is
// deleted with the JSON default. The allow-list is added in Finally, which runs after that
// convention. A type outside the list is the host's empty 415. The handler's 415 is a body
// that does not match an accepted type.
// MaxRequestBodySize is one byte over the handler's cap, so a body that is just too large
// reaches the handler and gets its 413 problem. Kestrel still stops a larger body (or a
// Content-Length over the limit) on the first read with BadHttpRequestException; HandleAsync
// turns that 413 into the same application/problem+json response instead of an unhandled error.
// WithTags("Feedback") is the tag the generator gives its siblings (namespace leaf), so Scalar
// groups this operation with them. Tags are not accepts metadata, so ClearDefaultAccepts keeps it.
// FileContentMetadata carries the name and size limits OpenApiBinaryContent publishes on the
// X-File-Name header and the 413. It is not accepts metadata either.
#endregion

namespace TimeWarp.Architecture.Features.Feedback;

using Microsoft.AspNetCore.Http.Metadata;
using TimeWarp.Architecture.Features.Feedback.Application;
using TimeWarp.Foundation;
using TimeWarp.Foundation.Features;

/// <summary>Hosts <c>feedback.upload-attachment</c>: a multipart upload of one pending attachment.</summary>
internal sealed class UploadFeedbackAttachmentEndpoint
  : BaseFastEndpoint<UploadFeedbackAttachment.Command, UploadFeedbackAttachment.Response>
{
  /// <inheritdoc />
  public override void Configure()
  {
    Post(UploadFeedbackAttachment.Command.RouteTemplate);
    AuthSchemes(AuthenticationSchemeNames.IdentitySession, AuthenticationSchemeNames.MockIdentitySession);
    Policies(PermissionIds.FeedbackFileSelf);
    RequestBinder(new UploadFeedbackAttachmentBinder());
    MaxRequestBodySize(FeedbackAttachmentRules.MaxBytes + 1L);
    // Finally, not Accepts(): ClearDefaultAccepts removes every accepts entry at build time.
    Description(builder =>
    {
      string[] contentTypes = FeedbackAttachmentRules.AllowedContentTypes;
      builder.WithTags("Feedback");
      builder.WithMetadata(new FileContentMetadata(
        ContentTypes: [],
        MaxFileNameLength: FeedbackAttachmentRules.MaxFileNameLength,
        MaxBytes: FeedbackAttachmentRules.MaxBytes));
      builder.ClearDefaultAccepts();
      builder.Finally(endpointBuilder =>
      {
        endpointBuilder.Metadata.Add(
          new AcceptsMetadata(contentTypes, typeof(UploadFeedbackAttachment.Command)));
      });
    });
  }

  /// <inheritdoc />
  public override async Task HandleAsync(UploadFeedbackAttachment.Command request, CancellationToken cancellationToken)
  {
    try
    {
      await base.HandleAsync(request, cancellationToken).ConfigureAwait(false);
    }
    catch (BadHttpRequestException exception)
      when (exception.StatusCode == StatusCodes.Status413PayloadTooLarge && !HttpContext.Response.HasStarted)
    {
      await SharedProblemDetailsHttp.WriteAsync(HttpContext.Response, FeedbackAttachmentHttp.TooLarge(), cancellationToken)
        .ConfigureAwait(false);
    }
  }
}
