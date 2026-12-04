#region Purpose
// Whether the feedback filing draft differs from the empty complaint form.
#endregion

#region Design
// Task 543. The empty draft is complaint, no title, no body, and email copy off.
// Attachment rows are not a field of this comparison. A markdown link in the body
// counts because the body changed.
#endregion

namespace TimeWarp.Architecture.Features.Feedback;

internal static class FeedbackFilingDirty
{
  public static readonly string FormKey =
    FormSuggestionState.KeyFor(typeof(FeedbackState.SubmitFeedbackActionSet.Action));

  public static bool IsDirty(SubmitFeedback.Command draftCommand)
  {
    ArgumentNullException.ThrowIfNull(draftCommand);
    return draftCommand.FeedbackKind != FeedbackKind.Complaint
      || !string.IsNullOrEmpty(draftCommand.Title)
      || !string.IsNullOrEmpty(draftCommand.Body)
      || draftCommand.EmailCopy;
  }
}
