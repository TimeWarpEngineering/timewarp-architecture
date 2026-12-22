#region Purpose
// Aggregate for one feedback filing: what the filer sent, its triage status, and its thread.
#endregion

#region Design
// FeedbackItemsModel supplies storage and length limits. File fixes the filing fields and
// starts triage at New and Unset. A filer needs an authenticated principal but no profile.
// Unset means not reviewed, including filings that predate severity.
// Admin endpoints check permissions. The aggregate guards owner identity and requires
// non-empty principals. Assignment, tags, merging and kind reclassification are deferred.
// The owner and author remain human when a linked agent acts on their behalf.
// PagePath accepts only an app-relative path without query or fragment. Blank optional
// text becomes null. Contracts mirror the limits without referencing the domain.
// Only named mutations append entries. Nothing deletes them. EF loads the backing list
// in arbitrary order, so Activity sorts by Sequence. Append advances LastActivityAt for polling.
// Invariants checks the thread against the current status, severity and timestamp at save.
// Private nesting keeps the validator out of assembly scanning.
#endregion

namespace TimeWarp.Architecture.Features.Feedback.Domain;

public sealed partial class FeedbackItem
{
  public const int MaxTitleLength = TitleMaxLength;
  public const int MaxBodyLength = BodyMaxLength;
  public const int MaxMessageLength = FeedbackActivity.BodyMaxLength;
  public const int MaxAppVersionLength = AppVersionMaxLength;
  public const int MaxPagePathLength = PagePathMaxLength;

  public partial IReadOnlyList<FeedbackActivity> Activity =>
    [.. ActivityList.OrderBy(feedbackActivity => feedbackActivity.Sequence)];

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

    return new FeedbackItem(
      FeedbackItemId.New(),
      ownerPrincipalId,
      feedbackKind,
      trimmedTitle,
      trimmedBody,
      filedAt,
      version,
      path,
      FeedbackStatus.New,
      FeedbackSeverity.Unset,
      filedAt,
      filedByAgentPrincipalId);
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

  private int NextSequence() => ActivityList.Count == 0 ? 1 : ActivityList.Max(feedbackActivity => feedbackActivity.Sequence) + 1;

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
      RuleFor(feedbackItem => feedbackItem.OwnerPrincipalId).NotEmpty();
      RuleFor(feedbackItem => feedbackItem.FeedbackKind).IsInEnum();
      RuleFor(feedbackItem => feedbackItem.Title).NotEmpty().MaximumLength(MaxTitleLength);
      RuleFor(feedbackItem => feedbackItem.Body).NotEmpty().MaximumLength(MaxBodyLength);
      RuleFor(feedbackItem => feedbackItem.AppVersion).MaximumLength(MaxAppVersionLength);
      RuleFor(feedbackItem => feedbackItem.PagePath)
        .MaximumLength(MaxPagePathLength)
        .Must(path => path is null || IsAppRelativePath(path))
        .WithMessage("PagePath must be an app-relative path with no query string or fragment.");
      RuleFor(feedbackItem => feedbackItem.FeedbackStatus).IsInEnum();
      RuleFor(feedbackItem => feedbackItem.FeedbackSeverity).IsInEnum();
      RuleFor(feedbackItem => feedbackItem.Activity)
        .Must(HaveDenseSequences)
        .WithMessage("Activity sequences must run 1..n without gaps.");
      RuleFor(feedbackItem => feedbackItem)
        .Must(StatusMatchesLastChange)
        .WithMessage("Status must equal the last status change (New when there is none).");
      RuleFor(feedbackItem => feedbackItem)
        .Must(SeverityMatchesLastChange)
        .WithMessage("Severity must equal the last severity change (Unset when there is none).");
      RuleFor(feedbackItem => feedbackItem)
        .Must(LastActivityMatchesLastEntry)
        .WithMessage("LastActivityAt must equal the last thread entry's At (FiledAt when there is none).");
      RuleForEach(feedbackItem => feedbackItem.Activity).ChildRules(inlineValidator =>
      {
        inlineValidator.RuleFor(feedbackActivity => feedbackActivity.FeedbackActivityKind).IsInEnum();
        inlineValidator.RuleFor(feedbackActivity => feedbackActivity.AuthorPrincipalId).NotEmpty();
        inlineValidator.When(feedbackActivity => feedbackActivity.FeedbackActivityKind == FeedbackActivityKind.StatusChange, () =>
        {
          inlineValidator.RuleFor(feedbackActivity => feedbackActivity.FromFeedbackStatus).NotNull().IsInEnum();
          inlineValidator.RuleFor(feedbackActivity => feedbackActivity.ToFeedbackStatus).NotNull().IsInEnum().NotEqual(FeedbackStatus.New);
          inlineValidator.RuleFor(feedbackActivity => feedbackActivity.Body).Null();
          inlineValidator.RuleFor(feedbackActivity => feedbackActivity.FromFeedbackSeverity).Null();
          inlineValidator.RuleFor(feedbackActivity => feedbackActivity.ToFeedbackSeverity).Null();
        });
        inlineValidator.When(feedbackActivity => feedbackActivity.FeedbackActivityKind == FeedbackActivityKind.SeverityChange, () =>
        {
          inlineValidator.RuleFor(feedbackActivity => feedbackActivity.FromFeedbackSeverity).NotNull().IsInEnum();
          inlineValidator.RuleFor(feedbackActivity => feedbackActivity.ToFeedbackSeverity).NotNull().IsInEnum().NotEqual(FeedbackSeverity.Unset);
          inlineValidator.RuleFor(feedbackActivity => feedbackActivity.ToFeedbackSeverity).NotEqual(feedbackActivity => feedbackActivity.FromFeedbackSeverity);
          inlineValidator.RuleFor(feedbackActivity => feedbackActivity.Body).Null();
          inlineValidator.RuleFor(feedbackActivity => feedbackActivity.FromFeedbackStatus).Null();
          inlineValidator.RuleFor(feedbackActivity => feedbackActivity.ToFeedbackStatus).Null();
        });
        inlineValidator.When(
          feedbackActivity => feedbackActivity.FeedbackActivityKind is FeedbackActivityKind.AdminReply
            or FeedbackActivityKind.FilerReply
            or FeedbackActivityKind.InternalNote,
          () =>
          {
            inlineValidator.RuleFor(feedbackActivity => feedbackActivity.Body).NotEmpty().MaximumLength(MaxMessageLength);
            inlineValidator.RuleFor(feedbackActivity => feedbackActivity.FromFeedbackStatus).Null();
            inlineValidator.RuleFor(feedbackActivity => feedbackActivity.ToFeedbackStatus).Null();
            inlineValidator.RuleFor(feedbackActivity => feedbackActivity.FromFeedbackSeverity).Null();
            inlineValidator.RuleFor(feedbackActivity => feedbackActivity.ToFeedbackSeverity).Null();
          });
      });
      RuleForEach(feedbackItem => feedbackItem.Activity)
        .Must((feedbackItem, feedbackActivity) =>
          feedbackActivity.FeedbackActivityKind != FeedbackActivityKind.FilerReply || feedbackActivity.AuthorPrincipalId == feedbackItem.OwnerPrincipalId)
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
      FeedbackActivity? lastFeedbackActivity = feedbackItem.Activity.LastOrDefault(feedbackActivity => feedbackActivity.FeedbackActivityKind == FeedbackActivityKind.StatusChange);
      return feedbackItem.FeedbackStatus == (lastFeedbackActivity?.ToFeedbackStatus ?? FeedbackStatus.New);
    }

    private static bool LastActivityMatchesLastEntry(FeedbackItem feedbackItem) =>
      feedbackItem.LastActivityAt == (feedbackItem.Activity.Count == 0 ? feedbackItem.FiledAt : feedbackItem.Activity[^1].At);

    private static bool SeverityMatchesLastChange(FeedbackItem feedbackItem)
    {
      FeedbackActivity? lastFeedbackActivity = feedbackItem.Activity.LastOrDefault(feedbackActivity => feedbackActivity.FeedbackActivityKind == FeedbackActivityKind.SeverityChange);
      return feedbackItem.FeedbackSeverity == (lastFeedbackActivity?.ToFeedbackSeverity ?? FeedbackSeverity.Unset);
    }
  }
}
