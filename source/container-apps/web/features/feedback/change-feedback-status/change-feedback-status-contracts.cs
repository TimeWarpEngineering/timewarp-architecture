#region Purpose
// Admin contract: move a feedback item to another status.
#endregion

#region Design
// Task 378. feedback.status on the human session schemes and the agent-token scheme. The rules
// are the same as before: New is refused and returns 400, the current status returns 409, and the change is
// recorded in the thread. It does not set severity. FilerEmailed is true only when the new
// status is one FeedbackStatusRules emails about (Planned, Completed, Declined), the filer's
// profile has an email, and the send completed — including when the caller is an agent. The
// response carries the updated admin view.
#endregion

namespace TimeWarp.Architecture.Features.Feedback;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.FeedbackStatus,
  AuthenticationSchemes = AuthenticationSchemeNames.IdentitySession + "," + AuthenticationSchemeNames.MockIdentitySession + "," + AuthenticationSchemeNames.AgentToken
)]
public static partial class ChangeFeedbackStatus
{
  [ApiRoute("api/admin/feedback/{FeedbackItemId:FeedbackItemId}/status", HttpVerb.Put)]
  [Operation("feedback.change-status", Description = "Move a feedback item to another status.", Group = "feedback")]
  [NotAggregate("Writes FeedbackItem through ChangeStatus, a checked transition that appends an entry; no agreement check covers a named mutation.")]
  public sealed partial class Command : IApiRequest, ICommand<OneOf<Response, SharedProblemDetails>>
  {
    [Description("The status to move the feedback item to.")]
    public FeedbackStatus FeedbackStatus { get; set; }
  }

  public sealed class Validator : AbstractValidator<Command>
  {
    public Validator()
    {
      RuleFor(command => command.FeedbackItemId).NotEmpty();
      RuleFor(command => command.FeedbackStatus)
        .IsInEnum()
        .NotEqual(FeedbackStatus.New)
        .WithMessage("An item cannot return to New.");
    }
  }

  public sealed class Response : BaseResponse
  {
    [Description("The feedback item after the status change.")]
    public FeedbackAdminView ItemFeedbackAdminView { get; }
    [Description("True when the filer was emailed about the change.")]
    public bool FilerEmailed { get; }

    public Response(FeedbackAdminView itemFeedbackAdminView, bool filerEmailed)
    {
      ItemFeedbackAdminView = Guard.Against.Null(itemFeedbackAdminView);
      FilerEmailed = filerEmailed;
    }
  }

  public static MockResponseFactory<Response> GetMockResponseFactory() =>
    apiRequest =>
    {
      FeedbackItemId feedbackItemId = apiRequest is Command { FeedbackItemId: { IsEmpty: false } routeFeedbackItemId }
        ? routeFeedbackItemId
        : FeedbackItemId.From(Guid.Parse("11111111-1111-1111-1111-111111111111"));
      FeedbackStatus feedbackStatus = apiRequest is Command { FeedbackStatus: var chosenFeedbackStatus } && chosenFeedbackStatus != FeedbackStatus.New
        ? chosenFeedbackStatus
        : FeedbackStatus.UnderReview;
      return new Response(FeedbackAdminView.Sample(feedbackItemId, feedbackStatus), FeedbackStatusRules.NotifiesFiler(feedbackStatus));
    };
}
