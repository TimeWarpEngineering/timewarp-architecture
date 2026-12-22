#region Purpose
// Root partial for NotificationState: the single notification region every page paints.
#endregion

#region Design
// One region, one owner, one shape (task 247). The shell's MessageBars host renders this
// list directly below the page header and above the first card; pages, cards, and feature
// components never render their own outcome bars (TWA0025). Handlers publish
// ProblemDetailsNotification / OutcomeNotification, components dispatch AddNotification /
// ReportProblem, and the region paints the result. Section and Card have no error slot;
// the shell host is the application surface.
// No INotificationService: it throws FluentServiceProviderException unless a provider is in
// the render tree, and headless SPA tests have no provider.
// Shape: Intent + Title + optional Body. A SharedProblemDetails maps Title→Title and
// Detail→Body (FromProblem); a Body that repeats the Title is dropped. Never "Error" as a
// title and never Title: Detail glued into one string.
// Dedupe: messages are keyed by (Intent, Title, Body). Pushing an identical message replaces
// the existing one (same Id, refreshed expiry) so a pipeline handler and a page reporting the
// same failure yield one bar. The visible stack is capped at MaxVisible; the host offers the
// hidden remainder behind a "+N more" affordance.
// Lifetime: Success bars carry AutoDismissAt (now + SuccessAutoDismissInterval) and the host
// expires them via ExpireMessages; everything else stays until DismissMessage or the route
// changes (NavigationListener → ClearOnNavigation). Initialize clears the list so a reset
// drops stale bars.
// Copy (task 313): CopyMessage marks the copied row with CopiedMessageId until CopiedUntil
// (now + CopiedConfirmationInterval). NextExpiry includes CopiedUntil, so the same host timer
// that expires Success bars also ends the "Copied" icon swap in RemoveExpired.
// Task 445: page-local bars copy through CopyMessageBar with the MessageBar control's own id,
// so CopiedMessageId may name a bar that is not in the list. RemoveExpired therefore clears it
// only when the confirmation ran out or the copied row itself expired.
// Namespace is Features substrate (not a product slice): DefaultApiHandler and other base
// handlers publish failures here, so every product may depend on it without TWA0009 opt-outs.
#endregion

namespace TimeWarp.Architecture.Features;

[StateAccess]
public sealed partial class NotificationState : State<NotificationState>
{
  public const int MaxVisible = 3;

  public static readonly TimeSpan SuccessAutoDismissInterval = TimeSpan.FromSeconds(6);

  public static readonly TimeSpan CopiedConfirmationInterval = TimeSpan.FromSeconds(2);

  private List<NotificationMessage> MessageBarList { get; set; } = [];

  public string? CopiedMessageId { get; private set; }

  public DateTimeOffset? CopiedUntil { get; private set; }

  public IReadOnlyList<NotificationMessage> Messages => MessageBarList;

  public IReadOnlyList<NotificationMessage> VisibleMessages =>
    MessageBarList.Count <= MaxVisible
      ? MessageBarList
      : MessageBarList.GetRange(MessageBarList.Count - MaxVisible, MaxVisible);

  public int HiddenCount => Math.Max(0, MessageBarList.Count - MaxVisible);

  public DateTimeOffset? NextExpiry
  {
    get
    {
      DateTimeOffset? autoDismiss = MessageBarList.Min(notificationMessage => notificationMessage.AutoDismissAt);
      return autoDismiss is null || (CopiedUntil is not null && CopiedUntil < autoDismiss)
        ? CopiedUntil
        : autoDismiss;
    }
  }

  public sealed record NotificationMessage
  (
    string Id,
    MessageBarIntent MessageBarIntent,
    string Title,
    string? Body,
    DateTimeOffset? AutoDismissAt
  );

  public NotificationState()
  {
    Initialize();
  }

  public sealed override void Initialize()
  {
    MessageBarList = [];
    ClearCopied();
  }

  public static (string Title, string? Body) FromProblem(SharedProblemDetails sharedProblemDetails)
  {
    string title = string.IsNullOrWhiteSpace(sharedProblemDetails.Title)
      ? sharedProblemDetails.Detail ?? "Request failed"
      : sharedProblemDetails.Title;
    string? body = string.IsNullOrWhiteSpace(sharedProblemDetails.Title) ? null : sharedProblemDetails.Detail;
    return (title, body);
  }

  internal void AddMessage(MessageBarIntent messageBarIntent, string title, string? body, DateTimeOffset now)
  {
    string normalizedTitle = title.Trim();
    string? normalizedBody = string.IsNullOrWhiteSpace(body) ? null : body.Trim();
    if (normalizedBody is not null
      && string.Equals(normalizedBody, normalizedTitle, StringComparison.OrdinalIgnoreCase))
    {
      normalizedBody = null;
    }

    DateTimeOffset? autoDismissAt =
      messageBarIntent == MessageBarIntent.Success ? now + SuccessAutoDismissInterval : null;

    int existingIndex = MessageBarList.FindIndex(notificationMessage =>
      notificationMessage.MessageBarIntent == messageBarIntent
      && string.Equals(notificationMessage.Title, normalizedTitle, StringComparison.Ordinal)
      && string.Equals(notificationMessage.Body, normalizedBody, StringComparison.Ordinal));

    if (existingIndex >= 0)
    {
      MessageBarList[existingIndex] = MessageBarList[existingIndex] with { AutoDismissAt = autoDismissAt };
      return;
    }

    MessageBarList.Add
    (
      new NotificationMessage
      (
        Guid.NewGuid().ToString("N"),
        messageBarIntent,
        normalizedTitle,
        normalizedBody,
        autoDismissAt
      )
    );
  }

  internal void RemoveMessage(string id)
  {
    MessageBarList.RemoveAll(notificationMessage => notificationMessage.Id == id);
    if (CopiedMessageId == id)
    {
      ClearCopied();
    }
  }

  internal void RemoveExpired(DateTimeOffset now)
  {
    bool copiedRowExpired = MessageBarList.Exists(notificationMessage =>
      notificationMessage.Id == CopiedMessageId && notificationMessage.AutoDismissAt is not null && notificationMessage.AutoDismissAt <= now);
    MessageBarList.RemoveAll(notificationMessage => notificationMessage.AutoDismissAt is not null && notificationMessage.AutoDismissAt <= now);
    if (copiedRowExpired || (CopiedUntil is not null && CopiedUntil <= now))
    {
      ClearCopied();
    }
  }

  internal void Clear()
  {
    MessageBarList.Clear();
    ClearCopied();
  }

  internal void MarkCopied(string id, DateTimeOffset now)
  {
    CopiedMessageId = id;
    CopiedUntil = now + CopiedConfirmationInterval;
  }

  private void ClearCopied()
  {
    CopiedMessageId = null;
    CopiedUntil = null;
  }
}
