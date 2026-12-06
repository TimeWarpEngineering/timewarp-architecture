#region Purpose
// One entry in a feedback item's activity thread: a status change, a severity change, a reply, or an internal note.
#endregion

#region Design
// Owned by FeedbackItem and created only through its named mutations (internal factories).
// Sequence is 1-based and dense within the item; it orders the thread and, with the item id,
// is the row key, so two writers appending the same position collide instead of interleaving.
// A status change carries From/To status and no body or severity. A severity change carries
// From/To severity and no body or status. Replies and notes carry a body and neither.
// IsVisibleToFiler is an allow-list (StatusChange, AdminReply, FilerReply) so InternalNote
// and SeverityChange stay hidden and a new kind cannot leak by falling through a denial.
#endregion

namespace TimeWarp.Architecture.Features.Feedback.Domain;

public sealed class FeedbackActivity
{
  private FeedbackActivity(
    int sequence,
    FeedbackActivityKind feedbackActivityKind,
    PrincipalId authorPrincipalId,
    string? body,
    FeedbackStatus? fromFeedbackStatus,
    FeedbackStatus? toFeedbackStatus,
    FeedbackSeverity? fromFeedbackSeverity,
    FeedbackSeverity? toFeedbackSeverity,
    DateTimeOffset at)
  {
    Sequence = sequence;
    FeedbackActivityKind = feedbackActivityKind;
    AuthorPrincipalId = authorPrincipalId;
    Body = body;
    FromFeedbackStatus = fromFeedbackStatus;
    ToFeedbackStatus = toFeedbackStatus;
    FromFeedbackSeverity = fromFeedbackSeverity;
    ToFeedbackSeverity = toFeedbackSeverity;
    At = at;
  }

  public int Sequence { get; }
  public FeedbackActivityKind FeedbackActivityKind { get; }
  public PrincipalId AuthorPrincipalId { get; }
  public string? Body { get; }
  public FeedbackStatus? FromFeedbackStatus { get; }
  public FeedbackStatus? ToFeedbackStatus { get; }
  public FeedbackSeverity? FromFeedbackSeverity { get; }
  public FeedbackSeverity? ToFeedbackSeverity { get; }
  public DateTimeOffset At { get; }

  public bool IsVisibleToFiler => FeedbackActivityKind is FeedbackActivityKind.StatusChange
    or FeedbackActivityKind.AdminReply
    or FeedbackActivityKind.FilerReply;

  internal static FeedbackActivity StatusChange(
    int sequence,
    PrincipalId authorPrincipalId,
    FeedbackStatus fromFeedbackStatus,
    FeedbackStatus toFeedbackStatus,
    DateTimeOffset at) =>
    new(
      sequence,
      FeedbackActivityKind.StatusChange,
      authorPrincipalId,
      body: null,
      fromFeedbackStatus,
      toFeedbackStatus,
      fromFeedbackSeverity: null,
      toFeedbackSeverity: null,
      at);

  internal static FeedbackActivity SeverityChange(
    int sequence,
    PrincipalId authorPrincipalId,
    FeedbackSeverity fromFeedbackSeverity,
    FeedbackSeverity toFeedbackSeverity,
    DateTimeOffset at) =>
    new(
      sequence,
      FeedbackActivityKind.SeverityChange,
      authorPrincipalId,
      body: null,
      fromFeedbackStatus: null,
      toFeedbackStatus: null,
      fromFeedbackSeverity,
      toFeedbackSeverity,
      at);

  internal static FeedbackActivity Message(
    int sequence,
    FeedbackActivityKind feedbackActivityKind,
    PrincipalId authorPrincipalId,
    string body,
    DateTimeOffset at) =>
    new(
      sequence,
      feedbackActivityKind,
      authorPrincipalId,
      body,
      fromFeedbackStatus: null,
      toFeedbackStatus: null,
      fromFeedbackSeverity: null,
      toFeedbackSeverity: null,
      at);
}
