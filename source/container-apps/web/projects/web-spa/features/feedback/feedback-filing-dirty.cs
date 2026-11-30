#region Purpose
// Whether the feedback filing draft differs from the empty complaint form.
#endregion

#region Design
// Task 543. The empty draft is complaint, no title, no body, and email copy off.
// Attachment rows are not a field of this comparison. A markdown link in the body
// counts because the body changed.
#endregion

namespace TimeWarp.Architecture.Features.Feedback;

/// <summary>Dirty check for the filing form on FeedbackListPage.</summary>
internal static class FeedbackFilingDirty
{
  /// <summary>Store key for the filing form.</summary>
  public static readonly string FormKey =
    FormSuggestionState.KeyFor(typeof(FeedbackState.SubmitFeedbackActionSet.Action));

  /// <summary>True when kind, title, body, or email copy differs from the empty draft.</summary>
  public static bool IsDirty(SubmitFeedback.Command draft)
  {
    ArgumentNullException.ThrowIfNull(draft);
    return draft.Kind != FeedbackKind.Complaint
      || !string.IsNullOrEmpty(draft.Title)
      || !string.IsNullOrEmpty(draft.Body)
      || draft.EmailCopy;
  }
}
