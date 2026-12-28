#region Purpose
// OpenFeedbackActionSet: loads one filing by id.
#endregion

#region Design
// Opening is read-only. The caller owns navigation. An agent can read another filing
// without replacing the thread at the current permalink. Failed page loads clear the
// item and thread, including requests that would otherwise roll back the transaction.
// Failures notify the shell and give the agent a generic error without exposing server details.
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

    internal sealed record OpenFailed(string Error);

    internal sealed class Handler : DefaultApiHandler<Action, Query, Response>
    {
      private readonly AgentCallOutcome AgentCallOutcome;
      private readonly NavigationManager NavigationManager;
      private FeedbackItemId RequestedFeedbackItemId;

      public Handler
      (
        IStore store,
        IWebServerApiService webServerApiService,
        ILogger<Handler> logger,
        IPublisher<ClientPipeline> publisher,
        AgentCallOutcome agentCallOutcome,
        NavigationManager navigationManager,
        IValidator<Query>? validator = null,
        AuthenticationStateProvider? authenticationStateProvider = null
      ) : base(store, webServerApiService, logger, publisher, validator, authenticationStateProvider)
      {
        AgentCallOutcome = agentCallOutcome;
        NavigationManager = navigationManager;
      }

      protected override bool HandleRequestExceptions => true;

      protected override Task<Query?> GetRequest(Action action, CancellationToken cancellationToken)
      {
        RequestedFeedbackItemId = action.FeedbackItemId;
        return Task.FromResult<Query?>(new Query { FeedbackItemId = action.FeedbackItemId });
      }

      protected override Task HandleSuccess(Response response, CancellationToken cancellationToken)
      {
        AgentCallOutcome.Set(response);
        if (ViewingAnotherFiling())
        {
          return Task.CompletedTask;
        }

        FeedbackState.CurrentResponse = response;
        FeedbackState.CurrentFeedbackStatus = response.FeedbackStatus;
        FeedbackState.CurrentActivity = response.Activity;
        FeedbackState.LastReplySucceeded = false;
        FeedbackState.LoadError = null;
        return Task.CompletedTask;
      }

      protected override async Task HandleError(SharedProblemDetails sharedProblemDetails, CancellationToken cancellationToken)
      {
        const string error = "This feedback item is not available.";
        AgentCallOutcome.Set(new OpenFailed(error));
        if (!ViewingAnotherFiling())
        {
          FeedbackState.CurrentResponse = null;
          FeedbackState.CurrentActivity = [];
          FeedbackState.CurrentFeedbackStatus = FeedbackStatus.New;
          FeedbackState.LastReplySucceeded = false;
          FeedbackState.LoadError = error;
        }

        await base.HandleError(sharedProblemDetails, cancellationToken);
      }

      private bool ViewingAnotherFiling()
      {
        string path = PageAgentScope.FromNavigation(NavigationManager);
        string prefix = FeedbackListPage.GetPageUrl() + "/";
        return path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
          && Guid.TryParse(path.AsSpan(prefix.Length), out Guid id)
          && id != RequestedFeedbackItemId.Value;
      }
    }
  }
}
