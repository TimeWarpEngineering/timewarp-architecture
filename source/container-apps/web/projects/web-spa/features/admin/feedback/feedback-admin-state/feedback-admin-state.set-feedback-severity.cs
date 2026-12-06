#region Purpose
// SetFeedbackSeverity action: records the open item's review severity.
#endregion

#region Design
// The response carries the updated item, which replaces Current. A review sends no email,
// so the toast does not mention the filer. The page dispatches this action; it does not call
// the endpoint itself.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Feedback;

using static SetFeedbackSeverity;

partial class FeedbackAdminState
{
  public static class SetFeedbackSeverityActionSet
  {
    [TrackAction]
    public sealed class Action : IBaseAction
    {
      public Action(FeedbackItemId feedbackItemId, FeedbackSeverity feedbackSeverity)
      {
        FeedbackItemId = feedbackItemId;
        FeedbackSeverity = feedbackSeverity;
      }

      public FeedbackItemId FeedbackItemId { get; }
      public FeedbackSeverity FeedbackSeverity { get; }
    }

    internal class Handler
    (
      IStore store,
      IWebServerApiService webServerApiService,
      ILogger<Handler> logger,
      IPublisher<ClientPipeline> publisher
    ) : DefaultApiHandler<Action, Command, Response>(store, webServerApiService, logger, publisher)
    {
      protected override Task<Command?> GetRequest(Action action, CancellationToken cancellationToken) =>
        Task.FromResult<Command?>(new Command { FeedbackItemId = action.FeedbackItemId, FeedbackSeverity = action.FeedbackSeverity });

      protected override async Task HandleSuccess(Response response, CancellationToken cancellationToken)
      {
        FeedbackAdminState.CurrentFeedbackAdminView = response.ItemFeedbackAdminView;
        await Publisher.Publish(new OutcomeNotification(MessageBarIntent.Success, "Severity set."), cancellationToken);
      }
    }
  }
}
