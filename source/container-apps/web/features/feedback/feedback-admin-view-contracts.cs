#region Purpose
// Wire shape of one feedback item as an administrator sees it: filing, status, attachments, thread.
#endregion

#region Design
// Returned by GetFeedbackForAdmin and by every admin mutation (status, reply, note), so the
// detail page always renders the server's state after a write without a second request.
// Activity includes internal notes. FilerHasEmail tells the admin whether a reply or a
// notifying status change will also reach the filer by email; the address itself is not sent.
// Attachments reuse GetFeedback.Attachment, whose DownloadPath the download endpoint serves to
// the owner and to admin.feedback.read, and whose IsFilePresent says whether that download still
// has a file (task 522).
// Task 336: OwnerDisplayName is the filer's profile display name, set only when the caller
// holds admin.profiles.read and the filer has a profile row; every admin endpoint that returns
// this view fills it the same way, so a mutation never blanks the name on the detail page.
// An agent token is not granted admin.profiles.read, so OwnerDisplayName stays null and the
// caller sees OwnerPrincipalId only. Severity (task 378) is on this view and not on the
// filer's contracts. LastActivityAt (task 520) is too: FiledAt, then the newest thread entry's
// time, including internal notes and severity changes the filer never sees.
// Task 521: AppVersion (the server's version at filing) and PagePath (the app path the filer was
// on) are admin-only too. Both are null on items filed before task 521 or filed without a path.
// Clone: Immutable (get-only members), so a State clone can share the instance.
// Sample: Deterministic sample for mock mode: one item under review with a reply and a note.
// Task 409: FiledByAgentPrincipalId is the linked agent that filed for the owner, null when the
// owner filed directly.
#endregion

namespace TimeWarp.Architecture.Features.Feedback;

public sealed class FeedbackAdminView : ICloneable
{
  public object Clone() => this;

  [Description("The feedback item's unique identifier.")]
  public FeedbackItemId FeedbackItemId { get; }
  [Description("The principal that filed the item.")]
  public PrincipalId OwnerPrincipalId { get; }
  [Description("What kind of feedback the item is.")]
  public FeedbackKind FeedbackKind { get; }
  [Description("The item's current triage status.")]
  public FeedbackStatus FeedbackStatus { get; }
  [Description("The item's review severity.")]
  public FeedbackSeverity FeedbackSeverity { get; }
  [Description("The item's title.")]
  public string Title { get; }
  [Description("The item's body text.")]
  public string Body { get; }
  [Description("When the item was filed.")]
  public DateTimeOffset FiledAt { get; }
  [Description("FiledAt, then the time of the newest thread entry (task 520).")]
  public DateTimeOffset LastActivityAt { get; }
  [Description("The app's informational version when the item was filed (task 521). Null on older items.")]
  public string? AppVersion { get; }
  [Description("The app path the filer was on, without query or fragment (task 521). Null when not sent.")]
  public string? PagePath { get; }
  [Description("Whether the filer's profile has an email. The handler reads it from the profile slice.")]
  [Computed]
  public bool FilerHasEmail { get; }
  [Description("Files linked at submit. They live in the attachment store, not on FeedbackItem.")]
  [Computed]
  public IReadOnlyList<GetFeedback.Attachment> Attachments { get; }
  [Description("The full thread, including internal notes and severity changes, oldest first.")]
  public IReadOnlyList<FeedbackActivityEntry> Activity { get; }
  [Description("The filer's profile display name (task 336). The handler reads it from the profile slice.")]
  [Computed]
  public string? OwnerDisplayName { get; }
  [Description("The linked agent that filed this item for its owner. Null when the owner filed directly.")]
  public PrincipalId? FiledByAgentPrincipalId { get; }

  public FeedbackAdminView(
    FeedbackItemId feedbackItemId,
    PrincipalId ownerPrincipalId,
    FeedbackKind feedbackKind,
    FeedbackStatus feedbackStatus,
    string title,
    string body,
    DateTimeOffset filedAt,
    DateTimeOffset lastActivityAt,
    bool filerHasEmail,
    IReadOnlyList<GetFeedback.Attachment>? attachments = null,
    IReadOnlyList<FeedbackActivityEntry>? activity = null,
    string? ownerDisplayName = null,
    FeedbackSeverity feedbackSeverity = FeedbackSeverity.Unset,
    string? appVersion = null,
    string? pagePath = null,
    PrincipalId? filedByAgentPrincipalId = null)
  {
    if (feedbackItemId.IsEmpty)
    {
      throw new ArgumentException("FeedbackItemId cannot be empty.", nameof(feedbackItemId));
    }

    FeedbackItemId = feedbackItemId;
    OwnerPrincipalId = Guard.Against.Default(ownerPrincipalId);
    if (!Enum.IsDefined(feedbackKind))
    {
      throw new ArgumentException("Kind must be a defined feedback kind.", nameof(feedbackKind));
    }

    if (!Enum.IsDefined(feedbackStatus))
    {
      throw new ArgumentException("Status must be a defined feedback status.", nameof(feedbackStatus));
    }

    if (!Enum.IsDefined(feedbackSeverity))
    {
      throw new ArgumentException("Severity must be a defined feedback severity.", nameof(feedbackSeverity));
    }

    FeedbackKind = feedbackKind;
    FeedbackStatus = feedbackStatus;
    FeedbackSeverity = feedbackSeverity;
    Title = Guard.Against.NullOrWhiteSpace(title);
    Body = Guard.Against.NullOrWhiteSpace(body);
    FiledAt = filedAt;
    LastActivityAt = lastActivityAt;
    FilerHasEmail = filerHasEmail;
    Attachments = attachments ?? [];
    Activity = activity ?? [];
    OwnerDisplayName = ownerDisplayName;
    AppVersion = appVersion;
    PagePath = pagePath;
    FiledByAgentPrincipalId = filedByAgentPrincipalId;
  }

  public static FeedbackAdminView Sample(FeedbackItemId feedbackItemId, FeedbackStatus feedbackStatus = FeedbackStatus.UnderReview)
  {
    var ownerPrincipalId = PrincipalId.From(Guid.Parse("33333333-3333-3333-3333-333333333333"));
    var adminPrincipalId = PrincipalId.From(Guid.Parse("44444444-4444-4444-4444-444444444444"));
    var filedAt = DateTimeOffset.Parse("2026-10-09T00:00:00Z");
    return new FeedbackAdminView(
      feedbackItemId,
      ownerPrincipalId,
      FeedbackKind.BugReport,
      feedbackStatus,
      "Mock bug report",
      "Mock body",
      filedAt,
      lastActivityAt: filedAt.AddHours(3),
      filerHasEmail: true,
      activity:
      [
        new FeedbackActivityEntry(1, FeedbackActivityKind.StatusChange, adminPrincipalId, null, FeedbackStatus.New, feedbackStatus, filedAt.AddHours(1)),
        new FeedbackActivityEntry(2, FeedbackActivityKind.AdminReply, adminPrincipalId, "Thanks, we are looking.", null, null, filedAt.AddHours(2)),
        new FeedbackActivityEntry(3, FeedbackActivityKind.InternalNote, adminPrincipalId, "Reproduced locally.", null, null, filedAt.AddHours(3)),
      ],
      ownerDisplayName: "Ada Lovelace",
      appVersion: "1.0.0-mock",
      pagePath: "/Counter");
  }
}
