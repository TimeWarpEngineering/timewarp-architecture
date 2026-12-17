#region Purpose
// Contract for downloading one feedback attachment.
#endregion

#region Design
// The browser loads the bytes with img src and anchors, so the endpoint writes the raw
// stream. There is no [ApiEndpoint] because the generated endpoint JSON-serializes success.
// A hand-written BaseFastEndpoint covers TWA0006. DownloadPath prefixes a slash: GetRoute
// is app-relative without one, and a relative api/... link from /Feedback would miss.
// The owner-or-read check is the handler's. The route has no policy. Schemes are the human
// sessions and the agent token, so an anonymous caller never reaches it. A read-only feedback
// admin is not stopped by the filer's feedback.file.self permission (task 314). feedback.read
// (task 378) is the agent's grant and also a human grant. admin.feedback.read stays accepted
// on a human session. An ordinary agent token is not evaluated under the human schemes. A
// linked agent acting for its human is evaluated on the human's permissions ∩ its grant, and
// needs feedback.file.self there even for the human's own file (task 409).
#endregion

namespace TimeWarp.Architecture.Features.Feedback;

[EndpointAuthorize
(
  AuthenticationSchemes = AuthenticationSchemeNames.SessionOrAgentToken
)]
public static partial class DownloadFeedbackAttachment
{
  public static string DownloadPath(FeedbackAttachmentId feedbackAttachmentId) =>
    "/" + new Query { FeedbackAttachmentId = feedbackAttachmentId }.GetRoute();

  [ApiRoute("api/feedback/attachments/{FeedbackAttachmentId:FeedbackAttachmentId}", HttpVerb.Get)]
  [Operation("feedback.download-attachment", Description = "Download a feedback attachment's bytes.", Group = "feedback")]
  [NotAggregate("Reads a FeedbackAttachment's bytes from the attachment store, not FeedbackItem state.")]
  public sealed partial class Query : IApiRequest, IQuery<OneOf<Response, SharedProblemDetails>>;

  public sealed class Validator : AbstractValidator<Query>
  {
    public Validator()
    {
      RuleFor(query => query.FeedbackAttachmentId).NotEmpty();
    }
  }

  public sealed class Response : BaseResponse
  {
    [Description("The attachment's bytes.")]
    public Stream ContentStream { get; }
    [Description("The attachment's media type.")]
    public string ContentType { get; }
    [Description("The attachment's file name.")]
    public string FileName { get; }

    public Response(Stream contentStream, string contentType, string fileName)
    {
      ContentStream = contentStream ?? throw new ArgumentNullException(nameof(contentStream));
      ContentType = Guard.Against.NullOrWhiteSpace(contentType);
      FileName = Guard.Against.NullOrWhiteSpace(fileName);
    }
  }

  public static MockResponseFactory<Response> GetMockResponseFactory() =>
    _ => new Response(new MemoryStream("%PDF-1.4"u8.ToArray()), FeedbackAttachmentRules.Pdf, "mock.pdf");
}
