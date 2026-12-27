#region Purpose
// AddFeedbackNote action: records an internal note the filer never sees.
#endregion

#region Design
// The response replaces Current. The page clears the draft only on ApiOutcome.Succeeded.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Feedback;

using static AddFeedbackNote;

partial class FeedbackAdminState
{
  public static class AddFeedbackNoteActionSet
  {
    [TrackAction]
    public sealed class Action : IBaseAction
    {
      public Action(FeedbackItemId feedbackItemId, string body)
      {
        FeedbackItemId = feedbackItemId;
        Body = body;
      }

      public FeedbackItemId FeedbackItemId { get; }
      public string Body { get; }
    }

    internal class Handler
    (
      IStore store,
      IWebServerApiService webServerApiService,
      ILogger<Handler> logger,
      IPublisher<ClientPipeline> publisher
    ) : DefaultApiHandler<Action, Command, Response>(store, webServerApiService, logger, publisher)
    {
      protected override Task<Command?> GetRequest(Action action, CancellationToken cancellationToken)
      {
        return Task.FromResult<Command?>(new Command { FeedbackItemId = action.FeedbackItemId, Body = action.Body });
      }

      protected override async Task HandleSuccess(Response response, CancellationToken cancellationToken)
      {
        FeedbackAdminState.CurrentFeedbackAdminView = response.ItemFeedbackAdminView;
        await Publisher.Publish(new OutcomeNotification(MessageBarIntent.Success, "Note added."), cancellationToken);
      }
    }
  }
}
