#region Purpose
// Aggregate for one feedback filing: what the filer sent, its triage status, and its thread.
#endregion

#region Design
// Private constructor and a File factory: the filing (owner, kind, title, body, filed-at) is
// complete at creation and never edited. Owner is the authenticated principal Guid, not a
// ProfileId — filing must succeed when the principal has no profile row.
// Task 314 adds triage. Status starts at New. Severity starts at Unset (task 378) and means
// "not reviewed", including rows filed before severity existed. The named mutations are the
// only writers: ChangeStatus (never back to New, never to the current status), SetSeverity
// (a defined value, never Unset, never the current value; does not move Status), AddAdminReply,
// AddFilerReply (owner only) and AddInternalNote (never shown to the filer). Each appends one
// FeedbackActivity. Status always equals the last status change's To (New when there is none).
// Severity always equals the last severity change's To (Unset when there is none). A status
// change does not set severity. Assignee, tags, merging and kind re-classification are
// deferred (decision 5), and nothing deletes thread entries.
// Task 520: LastActivityAt is FiledAt at filing and the At of each appended entry after that, so
// a poller can ask "what changed since T" with one list filter. Every append goes through
// Append, the one writer. The invariant ties it to the last entry by Sequence (FiledAt when
// there is none), which is also how the migration backfills existing rows.
// Task 521: AppVersion (the server's informational version) and PagePath (the app path the filer
// was on, no query or fragment) are filing fields, fixed at File like the rest. Both are optional
// and null on rows filed before they existed. File refuses a path that is not app-relative
// (must start with one '/', no '?', '#', backslash, whitespace or control characters) so a token in
// a query value or a foreign URL can never be stored; the contract validator applies the same
// rule first. A blank version or path is stored as null. MaxAppVersionLength and
// MaxPagePathLength are duplicated on the contract like the other lengths.
// Who may call the admin mutations is the endpoint's permission check; the aggregate only
// guards what it can know (owner identity for filer replies, non-empty principals).
// Activity is ordered by Sequence; EF loads owned rows in no particular order, so the getter
// sorts. MaxTitleLength, MaxBodyLength and MaxMessageLength are the domain length SSOT.
// Contract validators duplicate the literals because contracts must not reference domain.
// Task 409: FiledByAgentPrincipalId is the linked agent that filed for the owner (null when the
// owner filed directly), and every mutation takes the acting agent for its activity entry. The
// owner and author stay the human whose authority was used.
// The nested private Invariants validator is the save-time half (TWA0011/TWA0012). Private
// nesting keeps it out of AddValidatorsFromAssemblyContaining.
// The generators do not emit enum-as-string, an owned value object with a subset key and
// optional attributes, or a private value-object constructor. Activity stays hand-written
// until the generators support those facets.
// Behavior stays hand-written beside any model.
// CanChangeStatusTo: True when ChangeStatus would accept status.
// CanSetSeverityTo: True when SetSeverity would accept severity.
// AddInternalNote: Adds an admin-only note. The filer never sees it.
#endregion

namespace TimeWarp.Architecture.Features.Feedback.Domain;

public sealed class FeedbackItem : Entity<FeedbackItemId>, IAggregateRoot
{
  public const int MaxTitleLength = 200;
  public const int MaxBodyLength = 8000;
  public const int MaxMessageLength = 4000;
  public const int MaxAppVersionLength = 128;
  public const int MaxPagePathLength = 512;

  private readonly List<FeedbackActivity> ActivityList = [];

  private FeedbackItem(
    [TypeStemIdentifier("EF Core binds this constructor parameter to Entity<TId>.Id by name")] FeedbackItemId id,
    PrincipalId ownerPrincipalId,
    FeedbackKind feedbackKind,
    string title,
    string body,
    DateTimeOffset filedAt,
    string? appVersion,
    string? pagePath)
    : base(id)
  {
    OwnerPrincipalId = ownerPrincipalId;
    FeedbackKind = feedbackKind;
    Title = title;
    Body = body;
    FiledAt = filedAt;
    AppVersion = appVersion;
    PagePath = pagePath;
    FeedbackStatus = FeedbackStatus.New;
    LastActivityAt = filedAt;
  }

  public PrincipalId OwnerPrincipalId { get; }
  public FeedbackKind FeedbackKind { get; }
  public string Title { get; }
  public string Body { get; }
  public DateTimeOffset FiledAt { get; }

  public string? AppVersion { get; }

  public string? PagePath { get; }

  public FeedbackStatus FeedbackStatus { get; private set; }
  public FeedbackSeverity FeedbackSeverity { get; private set; } = FeedbackSeverity.Unset;

  public DateTimeOffset LastActivityAt { get; private set; }
  public PrincipalId? FiledByAgentPrincipalId { get; private set; }

  public IReadOnlyList<FeedbackActivity> Activity =>
    [.. ActivityList.OrderBy(entry => entry.Sequence)];

  public static FeedbackItem File(
    PrincipalId ownerPrincipalId,
    FeedbackKind feedbackKind,
    string title,
    string body,
    DateTimeOffset filedAt,
    string? appVersion = null,
    string? pagePath = null,
    PrincipalId? filedByAgentPrincipalId = null)
  {
    RequirePrincipal(ownerPrincipalId, nameof(ownerPrincipalId));
    if (!Enum.IsDefined(feedbackKind))
    {
      throw new ArgumentException("Kind must be a defined feedback kind.", nameof(feedbackKind));
    }

    string trimmedTitle = RequireText(title, MaxTitleLength, nameof(title));
    string trimmedBody = RequireText(body, MaxBodyLength, nameof(body));
    string? version = OptionalText(appVersion, MaxAppVersionLength, nameof(appVersion));
    string? path = OptionalText(pagePath, MaxPagePathLength, nameof(pagePath));
    if (path is not null && !IsAppRelativePath(path))
    {
      throw new ArgumentException(
        "Page path must be an app-relative path with no query string or fragment.",
        nameof(pagePath));
    }

    if (filedByAgentPrincipalId is { } agentPrincipalId && (agentPrincipalId.IsEmpty || agentPrincipalId == ownerPrincipalId))
    {
      throw new ArgumentException("The filing agent must be a non-empty principal other than the owner.", nameof(filedByAgentPrincipalId));
    }

    var fileFeedbackItem = new FeedbackItem(
      FeedbackItemId.New(),
      ownerPrincipalId,
      feedbackKind,
      trimmedTitle,
      trimmedBody,
      filedAt,
      version,
      path);
    fileFeedbackItem.FiledByAgentPrincipalId = filedByAgentPrincipalId;
    return fileFeedbackItem;
  }

  public static bool IsAppRelativePath(string path)
  {
    ArgumentNullException.ThrowIfNull(path);
    if (path.Length == 0 || path[0] != '/' || (path.Length > 1 && path[1] == '/'))
    {
      return false;
    }

    foreach (char character in path)
    {
      if (character is '?' or '#' or '\\' || char.IsWhiteSpace(character) || char.IsControl(character))
      {
        return false;
      }
    }

    return true;
  }

  public bool CanChangeStatusTo(FeedbackStatus feedbackStatus) =>
    Enum.IsDefined(feedbackStatus) && feedbackStatus != FeedbackStatus.New && feedbackStatus != FeedbackStatus;

  public FeedbackActivity ChangeStatus(
    FeedbackStatus feedbackStatus,
    PrincipalId adminPrincipalId,
    DateTimeOffset at,
    PrincipalId? actingAgentPrincipalId = null)
  {
    RequirePrincipal(adminPrincipalId, nameof(adminPrincipalId));
    if (!Enum.IsDefined(feedbackStatus))
    {
      throw new ArgumentException("Status must be a defined feedback status.", nameof(feedbackStatus));
    }

    if (feedbackStatus == FeedbackStatus.New)
    {
      throw new InvalidOperationException("A feedback item cannot return to New.");
    }

    if (feedbackStatus == FeedbackStatus)
    {
      throw new InvalidOperationException($"The feedback item is already {feedbackStatus}.");
    }

    var entryFeedbackActivity = FeedbackActivity.StatusChange(NextSequence(), adminPrincipalId, FeedbackStatus, feedbackStatus, at, actingAgentPrincipalId);
    FeedbackStatus = feedbackStatus;
    return Append(entryFeedbackActivity);
  }

  public bool CanSetSeverityTo(FeedbackSeverity feedbackSeverity) =>
    Enum.IsDefined(feedbackSeverity) && feedbackSeverity != FeedbackSeverity.Unset && feedbackSeverity != FeedbackSeverity;

  public FeedbackActivity SetSeverity(
    FeedbackSeverity feedbackSeverity,
    PrincipalId principalId,
    DateTimeOffset at,
    PrincipalId? actingAgentPrincipalId = null)
  {
    RequirePrincipal(principalId, nameof(principalId));
    if (!Enum.IsDefined(feedbackSeverity))
    {
      throw new ArgumentException("Severity must be a defined feedback severity.", nameof(feedbackSeverity));
    }

    if (feedbackSeverity == FeedbackSeverity.Unset)
    {
      throw new InvalidOperationException("A feedback item cannot return to Unset.");
    }

    if (feedbackSeverity == FeedbackSeverity)
    {
      throw new InvalidOperationException($"The feedback item is already {feedbackSeverity}.");
    }

    var entryFeedbackActivity = FeedbackActivity.SeverityChange(NextSequence(), principalId, FeedbackSeverity, feedbackSeverity, at, actingAgentPrincipalId);
    FeedbackSeverity = feedbackSeverity;
    return Append(entryFeedbackActivity);
  }

  public FeedbackActivity AddAdminReply(
    PrincipalId adminPrincipalId,
    string body,
    DateTimeOffset at,
    PrincipalId? actingAgentPrincipalId = null) =>
    AddMessage(FeedbackActivityKind.AdminReply, adminPrincipalId, body, at, actingAgentPrincipalId);

  public FeedbackActivity AddFilerReply(
    PrincipalId filerPrincipalId,
    string body,
    DateTimeOffset at,
    PrincipalId? actingAgentPrincipalId = null)
  {
    if (filerPrincipalId != OwnerPrincipalId)
    {
      throw new InvalidOperationException("Only the filer can add a filer reply.");
    }

    return AddMessage(FeedbackActivityKind.FilerReply, filerPrincipalId, body, at, actingAgentPrincipalId);
  }

  public FeedbackActivity AddInternalNote(
    PrincipalId adminPrincipalId,
    string body,
    DateTimeOffset at,
    PrincipalId? actingAgentPrincipalId = null) =>
    AddMessage(FeedbackActivityKind.InternalNote, adminPrincipalId, body, at, actingAgentPrincipalId);

  private FeedbackActivity AddMessage(
    FeedbackActivityKind feedbackActivityKind,
    PrincipalId authorPrincipalId,
    string body,
    DateTimeOffset at,
    PrincipalId? actingAgentPrincipalId)
  {
    RequirePrincipal(authorPrincipalId, nameof(authorPrincipalId));
    string trimmed = RequireText(body, MaxMessageLength, nameof(body));
    var entryFeedbackActivity = FeedbackActivity.Message(NextSequence(), feedbackActivityKind, authorPrincipalId, trimmed, at, actingAgentPrincipalId);
    return Append(entryFeedbackActivity);
  }

  private FeedbackActivity Append(FeedbackActivity entryFeedbackActivity)
  {
    ActivityList.Add(entryFeedbackActivity);
    LastActivityAt = entryFeedbackActivity.At;
    return entryFeedbackActivity;
  }

  private int NextSequence() => ActivityList.Count == 0 ? 1 : ActivityList.Max(entry => entry.Sequence) + 1;

  private static void RequirePrincipal(PrincipalId principalId, string name)
  {
    if (principalId.IsEmpty)
    {
      throw new ArgumentException("Principal id must be non-empty.", name);
    }
  }

  private static string RequireText(string value, int maxLength, string name)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(value, name);
    string trimmed = value.Trim();
    ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmed.Length, maxLength, name);
    return trimmed;
  }

  private static string? OptionalText(string? value, int maxLength, string name)
  {
    if (string.IsNullOrWhiteSpace(value))
    {
      return null;
    }

    string trimmed = value.Trim();
    ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmed.Length, maxLength, name);
    return trimmed;
  }

  private sealed class Invariants : AbstractValidator<FeedbackItem>
  {
    public Invariants()
    {
      RuleFor(item => item.OwnerPrincipalId).NotEmpty();
      RuleFor(item => item.FeedbackKind).IsInEnum();
      RuleFor(item => item.Title).NotEmpty().MaximumLength(MaxTitleLength);
      RuleFor(item => item.Body).NotEmpty().MaximumLength(MaxBodyLength);
      RuleFor(item => item.AppVersion).MaximumLength(MaxAppVersionLength);
      RuleFor(item => item.PagePath)
        .MaximumLength(MaxPagePathLength)
        .Must(path => path is null || IsAppRelativePath(path))
        .WithMessage("PagePath must be an app-relative path with no query string or fragment.");
      RuleFor(item => item.FeedbackStatus).IsInEnum();
      RuleFor(item => item.FeedbackSeverity).IsInEnum();
      RuleFor(item => item.Activity)
        .Must(HaveDenseSequences)
        .WithMessage("Activity sequences must run 1..n without gaps.");
      RuleFor(item => item)
        .Must(StatusMatchesLastChange)
        .WithMessage("Status must equal the last status change (New when there is none).");
      RuleFor(item => item)
        .Must(SeverityMatchesLastChange)
        .WithMessage("Severity must equal the last severity change (Unset when there is none).");
      RuleFor(item => item)
        .Must(LastActivityMatchesLastEntry)
        .WithMessage("LastActivityAt must equal the last thread entry's At (FiledAt when there is none).");
      RuleForEach(item => item.Activity).ChildRules(entry =>
      {
        entry.RuleFor(activity => activity.FeedbackActivityKind).IsInEnum();
        entry.RuleFor(activity => activity.AuthorPrincipalId).NotEmpty();
        entry.When(activity => activity.FeedbackActivityKind == FeedbackActivityKind.StatusChange, () =>
        {
          entry.RuleFor(activity => activity.FromFeedbackStatus).NotNull().IsInEnum();
          entry.RuleFor(activity => activity.ToFeedbackStatus).NotNull().IsInEnum().NotEqual(FeedbackStatus.New);
          entry.RuleFor(activity => activity.Body).Null();
          entry.RuleFor(activity => activity.FromFeedbackSeverity).Null();
          entry.RuleFor(activity => activity.ToFeedbackSeverity).Null();
        });
        entry.When(activity => activity.FeedbackActivityKind == FeedbackActivityKind.SeverityChange, () =>
        {
          entry.RuleFor(activity => activity.FromFeedbackSeverity).NotNull().IsInEnum();
          entry.RuleFor(activity => activity.ToFeedbackSeverity).NotNull().IsInEnum().NotEqual(FeedbackSeverity.Unset);
          entry.RuleFor(activity => activity.ToFeedbackSeverity).NotEqual(activity => activity.FromFeedbackSeverity);
          entry.RuleFor(activity => activity.Body).Null();
          entry.RuleFor(activity => activity.FromFeedbackStatus).Null();
          entry.RuleFor(activity => activity.ToFeedbackStatus).Null();
        });
        entry.When(
          activity => activity.FeedbackActivityKind is FeedbackActivityKind.AdminReply
            or FeedbackActivityKind.FilerReply
            or FeedbackActivityKind.InternalNote,
          () =>
          {
            entry.RuleFor(activity => activity.Body).NotEmpty().MaximumLength(MaxMessageLength);
            entry.RuleFor(activity => activity.FromFeedbackStatus).Null();
            entry.RuleFor(activity => activity.ToFeedbackStatus).Null();
            entry.RuleFor(activity => activity.FromFeedbackSeverity).Null();
            entry.RuleFor(activity => activity.ToFeedbackSeverity).Null();
          });
      });
      RuleForEach(item => item.Activity)
        .Must((item, activity) =>
          activity.FeedbackActivityKind != FeedbackActivityKind.FilerReply || activity.AuthorPrincipalId == item.OwnerPrincipalId)
        .WithMessage("A filer reply must be written by the owner.");
    }

    private static bool HaveDenseSequences(IReadOnlyList<FeedbackActivity> activity)
    {
      for (int index = 0; index < activity.Count; index++)
      {
        if (activity[index].Sequence != index + 1)
        {
          return false;
        }
      }

      return true;
    }

    private static bool StatusMatchesLastChange(FeedbackItem feedbackItem)
    {
      FeedbackActivity? lastFeedbackActivity = feedbackItem.Activity.LastOrDefault(entry => entry.FeedbackActivityKind == FeedbackActivityKind.StatusChange);
      return feedbackItem.FeedbackStatus == (lastFeedbackActivity?.ToFeedbackStatus ?? FeedbackStatus.New);
    }

    private static bool LastActivityMatchesLastEntry(FeedbackItem feedbackItem) =>
      feedbackItem.LastActivityAt == (feedbackItem.Activity.Count == 0 ? feedbackItem.FiledAt : feedbackItem.Activity[^1].At);

    private static bool SeverityMatchesLastChange(FeedbackItem feedbackItem)
    {
      FeedbackActivity? lastFeedbackActivity = feedbackItem.Activity.LastOrDefault(entry => entry.FeedbackActivityKind == FeedbackActivityKind.SeverityChange);
      return feedbackItem.FeedbackSeverity == (lastFeedbackActivity?.ToFeedbackSeverity ?? FeedbackSeverity.Unset);
    }
  }
}
