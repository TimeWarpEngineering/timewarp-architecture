#region Purpose
// Opens an attachment for its owner, or for an admin once it is filed.
#endregion

#region Design
// A missing id, another principal, and an admin asking for an unlinked draft are the same
// 404. After Link, the item owner may read. "Owner" is the request's subject, so a linked agent
// acting for the owner is the owner here. A cross-owner read needs admin.feedback.read or
// feedback.read. CallerPermissionCheck picks how each caller is evaluated (task 409 review M1):
// an ordinary agent token on its own scopes only, so a human role assigned to the same principal
// cannot supply admin.feedback.read (task 378 review M1); a human session on its roles; a
// delegated agent on the human's permissions ∩ the grant − never-delegable. A delegated caller
// also needs feedback.file.self in that set to read the subject's own file, because the route has
// no policy and the grant is the only thing that says the agent may touch feedback at all.
// admin.access alone opens the Admin area, not other people's files. An unlinked draft stays
// owner-only. The stream is the blob object; the endpoint writes it with the safe headers. A row
// whose bytes are gone (written before task 352 while bytes were in memory) is a 404 "attachment
// no longer available" for a caller who passed the access check; the row is left as it is.
#endregion

namespace TimeWarp.Architecture.Features.Feedback.Application;

using static TimeWarp.Architecture.Features.Feedback.DownloadFeedbackAttachment;

public sealed class DownloadFeedbackAttachment
{
  public sealed class Handler : IRequestHandler<Query, OneOf<Response, SharedProblemDetails>>
  {
    private static readonly string[] CrossOwnerReadPermissionIds =
    [
      PermissionIds.AdminFeedbackRead,
      PermissionIds.FeedbackRead,
    ];

    private readonly ICurrentPrincipalAccessor CurrentPrincipalAccessor;
    private readonly IFeedbackAttachmentStore FeedbackAttachmentStore;
    private readonly IFeedbackAttachmentBlobStore FeedbackAttachmentBlobStore;
    private readonly CallerPermissionCheck CallerPermissionCheck;

    public Handler(
      ICurrentPrincipalAccessor currentPrincipalAccessor,
      IFeedbackAttachmentStore feedbackAttachmentStore,
      IFeedbackAttachmentBlobStore feedbackAttachmentBlobStore,
      CallerPermissionCheck callerPermissionCheck)
    {
      CurrentPrincipalAccessor = currentPrincipalAccessor;
      FeedbackAttachmentStore = feedbackAttachmentStore;
      FeedbackAttachmentBlobStore = feedbackAttachmentBlobStore;
      CallerPermissionCheck = callerPermissionCheck;
    }

    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(
      Query request,
      CancellationToken cancellationToken)
    {
      CurrentCaller? currentCaller = await CurrentPrincipalAccessor
        .GetCurrentCallerAsync(cancellationToken)
        .ConfigureAwait(false);
      if (currentCaller is null)
      {
        return FeedbackProblems.Unauthenticated();
      }

      FeedbackAttachment? feedbackAttachment = await FeedbackAttachmentStore
        .FindAsync(request.FeedbackAttachmentId, cancellationToken)
        .ConfigureAwait(false);
      if (feedbackAttachment is null)
      {
        return FeedbackProblems.NotFound();
      }

      bool isOwner = feedbackAttachment.OwnerPrincipalId == currentCaller.SubjectPrincipalId;
      if (isOwner)
      {
        if (currentCaller.IsDelegated
          && !await CallerPermissionCheck.HasAsync(PermissionIds.FeedbackFileSelf, cancellationToken).ConfigureAwait(false))
        {
          return FeedbackProblems.NotFound();
        }
      }
      else if (feedbackAttachment.FeedbackItemId is null
        || !await CallerPermissionCheck.HasAnyAsync(CrossOwnerReadPermissionIds, cancellationToken).ConfigureAwait(false))
      {
        return FeedbackProblems.NotFound();
      }

      Stream? contentStream = await FeedbackAttachmentBlobStore
        .OpenReadAsync(feedbackAttachment.StorageKey, cancellationToken)
        .ConfigureAwait(false);
      if (contentStream is null)
      {
        return FeedbackProblems.AttachmentGone();
      }

      return new Response(contentStream: contentStream, contentType: feedbackAttachment.ContentType, fileName: feedbackAttachment.FileName);
    }
  }
}
