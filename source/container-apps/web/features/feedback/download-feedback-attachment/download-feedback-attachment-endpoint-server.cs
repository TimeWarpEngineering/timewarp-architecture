#region Purpose
// HTTP endpoint that writes a feedback attachment as raw bytes.
#endregion

#region Design
// Hand-written because the generated endpoint JSON-serializes TResponse, and img src cannot
// read that. HandleAsync replaces the base writer. Problems stay application/problem+json
// with the problem's own status, matching BaseFastEndpoint. Images are inline; other
// allow-listed types are attachments. nosniff and a private cache header go on every success.
// No route policy: a signed-in human or an agent token reaches the handler, which allows the
// owner. A human session may also hold admin.feedback.read or feedback.read. An agent token
// may hold feedback.read, and a role on that principal is not consulted (tasks 314 and 378).
// A delegated agent token is limited to its human's permissions ∩ the grant (task 409).
// A feedback.file.self route policy would 403 a read-only feedback admin whose role lacks
// the filing permission.
// Description.WithTags("Feedback") is the tag the generator gives its siblings (namespace leaf),
// so Scalar groups this operation with them. FileContentMetadata lists the allow-listed media
// types, which OpenApiBinaryContent publishes as the binary 200 content.
#endregion

namespace TimeWarp.Architecture.Features.Feedback;

internal sealed class DownloadFeedbackAttachmentEndpoint
  : BaseFastEndpoint<DownloadFeedbackAttachment.Query, DownloadFeedbackAttachment.Response>
{
  public override void Configure()
  {
    Get(DownloadFeedbackAttachment.Query.RouteTemplate);
    AuthSchemes(
      AuthenticationSchemeNames.IdentitySession,
      AuthenticationSchemeNames.MockIdentitySession,
      AuthenticationSchemeNames.AgentToken);
    Description(routeHandlerBuilder => routeHandlerBuilder
      .WithTags("Feedback")
      .WithMetadata(new FileContentMetadata(FeedbackAttachmentRules.AllowedContentTypes)));
  }

  public override async Task HandleAsync(
    DownloadFeedbackAttachment.Query request,
    CancellationToken cancellationToken)
  {
    ISender sender = HttpContext.RequestServices.GetRequiredService<ISender>();
    OneOf<DownloadFeedbackAttachment.Response, SharedProblemDetails> oneOf =
      await sender.Send(request, cancellationToken).ConfigureAwait(false);

    await oneOf.Match<Task>(
      async response =>
      {
        HttpContext.Response.StatusCode = StatusCodes.Status200OK;
        HttpContext.Response.ContentType = FeedbackAttachmentHttp.SafeContentType(response.ContentType);
        HttpContext.Response.Headers.ContentDisposition =
          FeedbackAttachmentHttp.ContentDisposition(response.FileName, response.ContentType);
        HttpContext.Response.Headers.XContentTypeOptions = "nosniff";
        HttpContext.Response.Headers.CacheControl = "private, no-store";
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
