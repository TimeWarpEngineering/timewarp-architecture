#region Purpose
// RemoveFeedbackAttachmentActionSet: drops one unfiled attachment from the draft list.
#endregion

#region Design
// Visibility Human. The response echoes the id. The row leaves DraftAttachments only when that
// id comes back, so a failed remove leaves the file on screen.
#endregion

namespace TimeWarp.Architecture.Features.Feedback;

using static RemoveFeedbackAttachment;

partial class FeedbackState
{
  internal static class RemoveFeedbackAttachmentActionSet
  {
    [CatalogAction
    (
      Description = "Remove one unfiled feedback attachment.",
      Permissions = [PermissionIds.FeedbackFileSelf],
      Visibility = ActionVisibility.Human
    )]
    [TrackAction]
    internal sealed class Action : IBaseAction
    {
      public Action(FeedbackAttachmentId feedbackAttachmentId)
      {
        FeedbackAttachmentId = feedbackAttachmentId;
      }

      public FeedbackAttachmentId FeedbackAttachmentId { get; }
    }

    internal sealed class Handler : DefaultApiHandler<Action, Command, Response>
    {
      public Handler
      (
        IStore store,
        IWebServerApiService webServerApiService,
        ILogger<Handler> logger,
        IPublisher<ClientPipeline> publisher,
        IValidator<Command>? validator = null,
        AuthenticationStateProvider? authenticationStateProvider = null
      ) : base(store, webServerApiService, logger, publisher, validator, authenticationStateProvider)
      {
      }

      protected override Task<Command?> GetRequest(Action action, CancellationToken cancellationToken)
      {
        return Task.FromResult<Command?>(new Command { FeedbackAttachmentId = action.FeedbackAttachmentId });
      }

      protected override Task HandleSuccess(Response response, CancellationToken cancellationToken)
      {
        FeedbackState.DraftAttachments = FeedbackState.DraftAttachments
          .Where(draftAttachment => draftAttachment.FeedbackAttachmentId != response.FeedbackAttachmentId)
          .ToList();
        return Task.CompletedTask;
      }
    }
  }
}
