#region Purpose
// Admin contract: set a feedback item's review severity.
#endregion

#region Design
// Task 378. feedback.severity on the human session schemes and the agent-token scheme.
// Unset is refused and returns 400: nothing returns an item to "not reviewed". The current severity
// returns 409. The change is a filer-invisible SeverityChange entry. It does not move status and sends
// no email. The response is the updated admin view. Administrator holds the permission, so the
// admin page can call it.
#endregion

namespace TimeWarp.Architecture.Features.Feedback;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.FeedbackSeverity,
  AuthenticationSchemes = AuthenticationSchemeNames.IdentitySession + "," + AuthenticationSchemeNames.MockIdentitySession + "," + AuthenticationSchemeNames.AgentToken
)]
public static partial class SetFeedbackSeverity
{
  [ApiRoute("api/admin/feedback/{FeedbackItemId:FeedbackItemId}/severity", HttpVerb.Put)]
  [Operation("feedback.set-severity", Description = "Set a feedback item's review severity.", Group = "feedback")]
  [NotAggregate("Writes FeedbackItem through SetSeverity, a checked transition that appends an entry; no agreement check covers a named mutation.")]
  public sealed partial class Command : IApiRequest, ICommand<OneOf<Response, SharedProblemDetails>>
  {
    [Description("The review severity to set.")]
    public FeedbackSeverity FeedbackSeverity { get; set; }
  }

  public sealed class Validator : AbstractValidator<Command>
  {
    public Validator()
    {
      RuleFor(command => command.FeedbackItemId).NotEmpty();
      RuleFor(command => command.FeedbackSeverity)
        .IsInEnum()
        .NotEqual(FeedbackSeverity.Unset)
        .WithMessage("An item cannot return to Unset.");
    }
  }

  public sealed class Response : BaseResponse
  {
    [Description("The feedback item after the severity change.")]
    public FeedbackAdminView ItemFeedbackAdminView { get; }

    public Response(FeedbackAdminView itemFeedbackAdminView)
    {
      ItemFeedbackAdminView = Guard.Against.Null(itemFeedbackAdminView);
    }
  }

  public static MockResponseFactory<Response> GetMockResponseFactory() =>
    apiRequest =>
    {
      FeedbackItemId feedbackItemId = apiRequest is Command { FeedbackItemId: { IsEmpty: false } routeFeedbackItemId }
        ? routeFeedbackItemId
        : FeedbackItemId.From(Guid.Parse("11111111-1111-1111-1111-111111111111"));
      return new Response(FeedbackAdminView.Sample(feedbackItemId));
    };
}
