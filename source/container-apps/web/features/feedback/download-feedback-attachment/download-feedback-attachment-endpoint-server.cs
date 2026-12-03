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
// A feedback.file.self route policy would 403 a read-only feedback admin whose role lacks
// the filing permission.
// Description.WithTags("Feedback") is the tag the generator gives its siblings (namespace leaf),
// so Scalar groups this operation with them. FileContentMetadata lists the allow-listed media
// types, which OpenApiBinaryContent publishes as the binary 200 content.
#endregion

namespace TimeWarp.Architecture.Features.Feedback;

using Microsoft.Extensions.DependencyInjection;
using TimeWarp.Architecture.Features.Feedback.Application;
using TimeWarp.Foundation;
using TimeWarp.Foundation.Features;

/// <summary>Hosts <c>feedback.download-attachment</c>: streams one attachment's bytes.</summary>
internal sealed class DownloadFeedbackAttachmentEndpoint
  : BaseFastEndpoint<DownloadFeedbackAttachment.Query, DownloadFeedbackAttachment.Response>
{
  /// <inheritdoc />
  public override void Configure()
  {
    Get(DownloadFeedbackAttachment.Query.RouteTemplate);
    AuthSchemes(
      AuthenticationSchemeNames.IdentitySession,
      AuthenticationSchemeNames.MockIdentitySession,
      AuthenticationSchemeNames.AgentToken);
    Description(builder => builder
      .WithTags("Feedback")
      .WithMetadata(new FileContentMetadata(FeedbackAttachmentRules.AllowedContentTypes)));
  }

  /// <inheritdoc />
  public override async Task HandleAsync(
    DownloadFeedbackAttachment.Query request,
    CancellationToken cancellationToken)
  {
    ISender sender = HttpContext.RequestServices.GetRequiredService<ISender>();
    OneOf<DownloadFeedbackAttachment.Response, SharedProblemDetails> oneOf =
      await sender.Send(request, cancellationToken).ConfigureAwait(false);

    await oneOf.Match<Task>(
      async success =>
      {
        HttpContext.Response.StatusCode = StatusCodes.Status200OK;
        HttpContext.Response.ContentType = FeedbackAttachmentHttp.SafeContentType(success.ContentType);
        HttpContext.Response.Headers.ContentDisposition =
          FeedbackAttachmentHttp.ContentDisposition(success.FileName, success.ContentType);
        HttpContext.Response.Headers.XContentTypeOptions = "nosniff";
        HttpContext.Response.Headers.CacheControl = "private, no-store";
        if (success.Content.CanSeek)
        {
          HttpContext.Response.ContentLength = success.Content.Length;
        }

        await using Stream content = success.Content;
        await content.CopyToAsync(HttpContext.Response.Body, cancellationToken).ConfigureAwait(false);
      },
      problem => SharedProblemDetailsHttp.WriteAsync(HttpContext.Response, problem, cancellationToken));
  }
}
