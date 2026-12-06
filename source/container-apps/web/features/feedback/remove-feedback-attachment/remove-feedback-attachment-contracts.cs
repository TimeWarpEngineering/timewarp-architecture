#region Purpose
// Contract for removing an attachment that has not been filed yet.
#endregion

#region Design
// Delete carries only the route id, so the generated JSON endpoint is enough. A filed
// attachment returns 409 from the handler and stays on the item. GetMockResponseFactory
// echoes the route id so mock mode can drop the draft row.
#endregion

namespace TimeWarp.Architecture.Features.Feedback;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.FeedbackFileSelf,
  AuthenticationSchemes = AuthenticationSchemeNames.IdentitySession + "," + AuthenticationSchemeNames.MockIdentitySession
)]
public static partial class RemoveFeedbackAttachment
{
  [ApiRoute("api/feedback/attachments/{FeedbackAttachmentId:FeedbackAttachmentId}", HttpVerb.Delete)]
  [Operation("feedback.remove-attachment", Description = "Remove a pending attachment the current user uploaded.", Group = "feedback")]
  [NotAggregate("Deletes a pending FeedbackAttachment, which is its own entity, not FeedbackItem state.")]
  public sealed partial class Command : IApiRequest, ICommand<OneOf<Response, SharedProblemDetails>>;

  public sealed class Validator : AbstractValidator<Command>
  {
    public Validator()
    {
      RuleFor(command => command.FeedbackAttachmentId).NotEmpty();
    }
  }

  public sealed class Response : BaseResponse
  {
    [Description("The identifier of the removed attachment.")]
    public FeedbackAttachmentId FeedbackAttachmentId { get; }

    public Response(FeedbackAttachmentId feedbackAttachmentId)
    {
      FeedbackAttachmentId = Guard.Against.Default(feedbackAttachmentId);
    }
  }

  public static MockResponseFactory<Response> GetMockResponseFactory() =>
    request =>
    {
      FeedbackAttachmentId feedbackAttachmentId = request is Command { FeedbackAttachmentId: var routeFeedbackAttachmentId } && !routeFeedbackAttachmentId.IsEmpty
        ? routeFeedbackAttachmentId
        : default;
      return new Response(feedbackAttachmentId.IsEmpty
        ? FeedbackAttachmentId.From(Guid.Parse("33333333-3333-3333-3333-333333333333"))
        : feedbackAttachmentId);
    };
}
