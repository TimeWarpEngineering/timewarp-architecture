#region Purpose
// Wire shape of one entry in a feedback item's activity thread.
#endregion

#region Design
// Shared by the filer's view (GetFeedback, ReplyAsFiler) and the admin view (FeedbackAdminView).
// The server decides what each audience sees: the filer never receives InternalNote or
// SeverityChange entries, and AuthorPrincipalId is null on the filer's copy so an
// administrator's identity is not disclosed (the kind already says "admin" or "you"). A status
// change has From/To status and no body or severity. A severity change has From/To severity
// and no body or status. Replies and notes have a body and neither. Null severity properties
// are omitted from JSON, so a filer document, which never contains a severity entry, has no
// severity field.
// Clone: Immutable (get-only members), so a State clone can share the instance.
// Task 409: ViaLinkedAgent says a linked agent made the entry for its author (delegation). Every
// audience sees it, so the filer can tell "your agent replied". ActingAgentPrincipalId names that
// agent and, like AuthorPrincipalId, is null on the filer's copy.
#endregion

namespace TimeWarp.Architecture.Features.Feedback;

public sealed class FeedbackActivityEntry : ICloneable
{
  public object Clone() => this;

  [Description("The entry's position in the thread.")]
  public int Sequence { get; }
  [Description("What kind of thread entry this is.")]
  public FeedbackActivityKind FeedbackActivityKind { get; }
  [Description("The entry's author, projected from the root's Guid. The handler sets it to null on the filer's copy (see Design), so the wire type widens it to Guid?, which TWA0041 accepts on a read.")]
  public PrincipalId? AuthorPrincipalId { get; }
  [Description("Final surviving account for a merged author, admin view only.")]
  [Computed]
  [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
  public SurvivingAccount? AuthorSurvivingAccount { get; }
  [Description("The entry text. Present on replies and notes.")]
  public string? Body { get; }
  [Description("The status before the change. Present on status changes.")]
  public FeedbackStatus? FromFeedbackStatus { get; }
  [Description("The status after the change. Present on status changes.")]
  public FeedbackStatus? ToFeedbackStatus { get; }
  [Description("When the entry was added.")]
  public DateTimeOffset At { get; }

  [Description("The severity before the change. Present on severity changes.")]
  [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
  public FeedbackSeverity? FromFeedbackSeverity { get; }

  [Description("The severity after the change. Present on severity changes.")]
  [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
  public FeedbackSeverity? ToFeedbackSeverity { get; }

  [Description("True when a linked agent made this entry for its author.")]
  public bool ViaLinkedAgent { get; }

  [Description("The linked agent that made this entry for its author. Null when the author acted directly, and on the filer's copy.")]
  public PrincipalId? ActingAgentPrincipalId { get; }

  public FeedbackActivityEntry(
    int sequence,
    FeedbackActivityKind feedbackActivityKind,
    PrincipalId? authorPrincipalId,
    string? body,
    FeedbackStatus? fromFeedbackStatus,
    FeedbackStatus? toFeedbackStatus,
    DateTimeOffset at,
    FeedbackSeverity? fromFeedbackSeverity = null,
    FeedbackSeverity? toFeedbackSeverity = null,
    bool viaLinkedAgent = false,
    PrincipalId? actingAgentPrincipalId = null,
    SurvivingAccount? authorSurvivingAccount = null)
  {
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sequence);
    if (!Enum.IsDefined(feedbackActivityKind))
    {
      throw new ArgumentException("Kind must be a defined activity kind.", nameof(feedbackActivityKind));
    }

    Sequence = sequence;
    FeedbackActivityKind = feedbackActivityKind;
    AuthorPrincipalId = authorPrincipalId;
    AuthorSurvivingAccount = authorSurvivingAccount;
    Body = body;
    FromFeedbackStatus = fromFeedbackStatus;
    ToFeedbackStatus = toFeedbackStatus;
    At = at;
    FromFeedbackSeverity = fromFeedbackSeverity;
    ToFeedbackSeverity = toFeedbackSeverity;
    ViaLinkedAgent = viaLinkedAgent || actingAgentPrincipalId is not null;
    ActingAgentPrincipalId = actingAgentPrincipalId;
  }
}
