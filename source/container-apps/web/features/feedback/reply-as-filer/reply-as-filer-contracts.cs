#region Purpose
// Filer contract: answer in the thread of one of the caller's own feedback items.
#endregion

#region Design
// Task 314 decision 2. feedback.file.self, like the other filing endpoints. Another principal's
// item and a missing id are the same 404. The response carries the item's current status and
// the filer-visible thread (no internal notes, no admin identities), so the permalink page
// renders the server's state after the write. The 4000 literal duplicates
// FeedbackItem.MaxMessageLength.
// SessionOrAgentToken (task 409): a linked agent acting for the human reaches this contract;
// the policy uses the human's permissions limited by the grant (AuthenticationSchemeNames Design).
#endregion

namespace TimeWarp.Architecture.Features.Feedback;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.FeedbackFileSelf,
  AuthenticationSchemes = AuthenticationSchemeNames.SessionOrAgentToken
)]
public static partial class ReplyAsFiler
{
  public const int MaxBodyLength = 4000;

  [ApiRoute("api/feedback/{FeedbackItemId:FeedbackItemId}/replies", HttpVerb.Post)]
  [Operation("feedback.reply-as-filer", Description = "Add the filer's reply to their own feedback item.", Group = "feedback")]
  [NotAggregate("Appends a thread entry through FeedbackItem.AddFilerReply; Body is the entry's body, not FeedbackItem.Body.")]
  public sealed partial class Command : IApiRequest, ICommand<OneOf<Response, SharedProblemDetails>>
  {
    [Description("The reply text. Required.")]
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
    [Description("The feedback item's unique identifier.")]
    public FeedbackItemId FeedbackItemId { get; }
    [Description("The item's status after the reply.")]
    public FeedbackStatus FeedbackStatus { get; }
    [Description("The thread entries the filer may see, oldest first.")]
    public IReadOnlyList<FeedbackActivityEntry> Activity { get; }

    public Response(FeedbackItemId feedbackItemId, FeedbackStatus feedbackStatus, IReadOnlyList<FeedbackActivityEntry>? activity = null)
    {
      if (feedbackItemId.IsEmpty)
      {
        throw new ArgumentException("FeedbackItemId cannot be empty.", nameof(feedbackItemId));
      }

      FeedbackItemId = feedbackItemId;
      if (!Enum.IsDefined(feedbackStatus))
      {
        throw new ArgumentException("Status must be a defined feedback status.", nameof(feedbackStatus));
      }

      FeedbackStatus = feedbackStatus;
      Activity = activity ?? [];
    }
  }

  public static MockResponseFactory<Response> GetMockResponseFactory() =>
    apiRequest =>
    {
      FeedbackItemId feedbackItemId = apiRequest is Command { FeedbackItemId: { IsEmpty: false } routeFeedbackItemId }
        ? routeFeedbackItemId
        : FeedbackItemId.From(Guid.Parse("11111111-1111-1111-1111-111111111111"));
      string body = apiRequest is Command { Body: { Length: > 0 } text } ? text : "Mock answer";
      return new Response(
        feedbackItemId,
        FeedbackStatus.UnderReview,
        [new FeedbackActivityEntry(1, FeedbackActivityKind.FilerReply, null, body, null, null, DateTimeOffset.Parse("2026-10-09T01:00:00Z"))]);
    };
}
