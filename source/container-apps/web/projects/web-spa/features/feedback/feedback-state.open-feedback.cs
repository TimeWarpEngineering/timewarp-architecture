#region Purpose
// OpenFeedbackActionSet: loads one filing by id.
#endregion

#region Design
// Opening is read-only. The caller owns navigation. Every failed load clears the
// item and thread, including requests that would otherwise roll back the transaction.
// [UntrustedAgentResult]: the agent result is the filing, text a person wrote.
#endregion

namespace TimeWarp.Architecture.Features.Feedback;

using static GetFeedback;

partial class FeedbackState
{
  public static class OpenFeedbackActionSet
  {
    [CatalogAction
    (
      Description = "Open one of your feedback filings by id.",
      Permissions = [PermissionIds.FeedbackFileSelf],
      Visibility = ActionVisibility.Both
    )]
    [TrackAction]
    [UntrustedAgentResult]
    public sealed class Action : IBaseAction
    {
      public Action(FeedbackItemId feedbackItemId)
      {
        FeedbackItemId = feedbackItemId;
      }

      public FeedbackItemId FeedbackItemId { get; }
    }

    internal sealed class Handler : DefaultApiHandler<Action, Query, Response>
    {
      private readonly AgentCallOutcome AgentCallOutcome;

      public Handler
      (
        IStore store,
        IWebServerApiService webServerApiService,
        ILogger<Handler> logger,
        IPublisher<ClientPipeline> publisher,
        AgentCallOutcome agentCallOutcome,
        IValidator<Query>? validator = null,
        AuthenticationStateProvider? authenticationStateProvider = null
      ) : base(store, webServerApiService, logger, publisher, validator, authenticationStateProvider)
      {
        AgentCallOutcome = agentCallOutcome;
      }

      protected override bool HandleRequestExceptions => true;

      protected override Task<Query?> GetRequest(Action action, CancellationToken cancellationToken)
      {
        return Task.FromResult<Query?>(new Query { FeedbackItemId = action.FeedbackItemId });
      }

      protected override Task HandleSuccess(Response response, CancellationToken cancellationToken)
      {
        FeedbackState.CurrentResponse = response;
        FeedbackState.CurrentFeedbackStatus = response.FeedbackStatus;
        FeedbackState.CurrentActivity = response.Activity;
        FeedbackState.LastReplySucceeded = false;
        FeedbackState.LoadError = null;
        AgentCallOutcome.Set(response);
        return Task.CompletedTask;
      }

      protected override async Task HandleError(SharedProblemDetails sharedProblemDetails, CancellationToken cancellationToken)
      {
        FeedbackState.CurrentResponse = null;
        FeedbackState.CurrentActivity = [];
        FeedbackState.CurrentFeedbackStatus = FeedbackStatus.New;
        FeedbackState.LastReplySucceeded = false;
        FeedbackState.LoadError = "This feedback item is not available.";

        await base.HandleError(sharedProblemDetails, cancellationToken);
      }
    }
  }
}
