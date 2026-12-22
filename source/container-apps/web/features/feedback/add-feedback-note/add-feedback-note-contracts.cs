#region Purpose
// Admin contract: add an internal note to a feedback item.
#endregion

#region Design
// Task 378. feedback.note on the human session schemes and the agent-token scheme. An internal
// note is a thread entry the filer never sees, and no email is sent. ReplyToFeedback stays on
// admin.feedback.manage and, since task 409, takes human sessions and the agent token. The
// 4000 literal duplicates FeedbackItem.MaxMessageLength.
#endregion

namespace TimeWarp.Architecture.Features.Feedback;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.FeedbackNote,
  AuthenticationSchemes = AuthenticationSchemeNames.IdentitySession + "," + AuthenticationSchemeNames.MockIdentitySession + "," + AuthenticationSchemeNames.AgentToken
)]
public static partial class AddFeedbackNote
{
  public const int MaxBodyLength = 4000;

  [ApiRoute("api/admin/feedback/{FeedbackItemId:FeedbackItemId}/notes", HttpVerb.Post)]
  [Operation("feedback.add-note", Description = "Add an internal note that the filer never sees.", Group = "feedback")]
  [NotAggregate("Appends a thread entry through FeedbackItem.AddInternalNote; Body is the entry's body, not FeedbackItem.Body.")]
  public sealed partial class Command : IApiRequest, ICommand<OneOf<Response, SharedProblemDetails>>
  {
    [Description("The note text. Required. Only administrators and agents see it, never the filer.")]
    public string Body { get; set; } = null!;
  }

  public sealed class Validator : AbstractValidator<Command>
  {
    public Validator()
    {
      RuleFor(command => command.FeedbackItemId).NotEmpty();
      RuleFor(command => command.Body).NotEmpty().MaximumLength(MaxBodyLength);
    }
  }

  public sealed class Response : BaseResponse
  {
    [Description("The feedback item with its updated thread.")]
    public FeedbackAdminView ItemFeedbackAdminView { get; }

    public Response(FeedbackAdminView itemFeedbackAdminView)
    {
      ItemFeedbackAdminView = Guard.Against.Null(itemFeedbackAdminView);
    }
  }

  public static MockResponseFactory<Response> GetMockResponseFactory() =>
    apiRequest => new Response(FeedbackAdminView.Sample(
      apiRequest is Command { FeedbackItemId: { IsEmpty: false } routeFeedbackItemId }
        ? routeFeedbackItemId
        : FeedbackItemId.From(Guid.Parse("11111111-1111-1111-1111-111111111111"))));
}
