#region Purpose
// Admin contract: open any principal's feedback item with its full thread.
#endregion

#region Design
// Task 378. feedback.read on the human session schemes and the agent-token scheme. Unlike
// GetFeedback there is no owner check, and the thread includes internal notes and severity
// changes. A missing id is 404. Administrator holds feedback.read, so the admin UI keeps working.
#endregion

namespace TimeWarp.Architecture.Features.Feedback;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.FeedbackRead,
  AuthenticationSchemes = AuthenticationSchemeNames.IdentitySession + "," + AuthenticationSchemeNames.MockIdentitySession + "," + AuthenticationSchemeNames.AgentToken
)]
public static partial class GetFeedbackForAdmin
{
  [ApiRoute("api/admin/feedback/{FeedbackItemId:FeedbackItemId}", HttpVerb.Get)]
  [Operation("feedback.get-for-admin", Description = "Get one feedback item with its full thread for triage.", Group = "feedback")]
  public sealed partial class Query : IApiRequest, IQuery<OneOf<Response, SharedProblemDetails>>;

  public sealed class Validator : AbstractValidator<Query>
  {
    public Validator()
    {
      RuleFor(query => query.FeedbackItemId).NotEmpty();
    }
  }

  public sealed class Response : BaseResponse
  {
    [Description("The feedback item with its full thread, including internal notes.")]
    public FeedbackAdminView ItemFeedbackAdminView { get; }

    public Response(FeedbackAdminView itemFeedbackAdminView)
    {
      ItemFeedbackAdminView = Guard.Against.Null(itemFeedbackAdminView);
    }
  }

  public static MockResponseFactory<Response> GetMockResponseFactory() =>
    apiRequest => new Response(FeedbackAdminView.Sample(
      apiRequest is Query { FeedbackItemId: { IsEmpty: false } routeFeedbackItemId }
        ? routeFeedbackItemId
        : FeedbackItemId.From(Guid.Parse("11111111-1111-1111-1111-111111111111"))));
}
