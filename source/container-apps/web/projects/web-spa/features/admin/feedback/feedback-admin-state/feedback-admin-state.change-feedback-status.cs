#region Purpose
// ChangeFeedbackStatus action: moves the open item to another status.
#endregion

#region Design
// The response carries the updated item, which replaces Current. The success toast says whether
// the filer was emailed (only some statuses notify, and only filers with an email on file).
#endregion

namespace TimeWarp.Architecture.Features.Admin.Feedback;

using static ChangeFeedbackStatus;

partial class FeedbackAdminState
{
  public static class ChangeFeedbackStatusActionSet
  {
    [TrackAction]
    public sealed class Action : IBaseAction
    {
      public Action(FeedbackItemId feedbackItemId, FeedbackStatus feedbackStatus)
      {
        FeedbackItemId = feedbackItemId;
        FeedbackStatus = feedbackStatus;
      }

      public FeedbackItemId FeedbackItemId { get; }
      public FeedbackStatus FeedbackStatus { get; }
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
        Task.FromResult<Command?>(new Command { FeedbackItemId = action.FeedbackItemId, FeedbackStatus = action.FeedbackStatus });

      protected override async Task HandleSuccess(Response response, CancellationToken cancellationToken)
      {
        FeedbackAdminState.CurrentFeedbackAdminView = response.ItemFeedbackAdminView;
        string title = response.FilerEmailed ? "Status changed. The filer was emailed." : "Status changed.";
        await Publisher.Publish(new OutcomeNotification(MessageBarIntent.Success, title), cancellationToken);
      }
    }
  }
}
