#region Purpose
// CopyMessage action: writes one shell message bar's text to the clipboard and confirms it.
#endregion

#region Design
// Task 313. The MessageBars Copy button only dispatches; this handler does the clipboard
// interop through ClipboardJsModule (TWA0026: no IJSRuntime in components). Copied text is
// ClipboardText: Title, plus a blank line and Body when there is a body.
// Confirmation is an icon swap on the row (Copy → Checkmark, label "Copied"), not a Success
// bar: a Success bar would push the oldest bar behind "+N more" and could hide the very error
// being copied. MarkCopied stamps CopiedUntil, which NextExpiry includes, so the host's existing
// ExpireMessages timer swaps the icon back — no second timer.
// ClipboardJsModule.TryWriteTextAsync classifies the write: Denied (a rejection or an interop
// timeout) becomes a Warning bar with ClipboardJsModule.DeniedBody; nothing throws. Cancelled
// (the host was disposed) does nothing. ClipboardJsModule already swallows a dropped Server
// circuit. An unknown id (the bar was dismissed or expired
// before the click landed) is a no-op.
// WriteAndConfirmAsync is shared with CopyMessageBar (task 445), so a page-local bar copies,
// confirms, and warns exactly like a shell row.
// CopyMessageActionSet: Named ...ActionSet so the generator emits `NotificationState.CopyMessage(id)`.
#endregion

namespace TimeWarp.Architecture.Features;

partial class NotificationState
{
  public const string CopyFailedTitle = "Couldn't copy the message.";

  public static string ClipboardText(NotificationMessage notificationMessage)
  {
    ArgumentNullException.ThrowIfNull(notificationMessage);
    return ClipboardText(notificationMessage.Title, notificationMessage.Body);
  }

  public static string ClipboardText(string title, string? body) =>
    string.IsNullOrWhiteSpace(body) ? title : $"{title}\n\n{body}";

  private static async ValueTask WriteAndConfirmAsync
  (
    NotificationState notificationState,
    IJSRuntime jsRuntime,
    string copiedId,
    string text,
    CancellationToken cancellationToken
  )
  {
    switch (await ClipboardJsModule.TryWriteTextAsync(jsRuntime, text, cancellationToken))
    {
      case ClipboardJsModule.WriteResult.Written:
        notificationState.MarkCopied(copiedId, DateTimeOffset.UtcNow);
        break;
      case ClipboardJsModule.WriteResult.Denied:
        notificationState.AddMessage(MessageBarIntent.Warning, CopyFailedTitle, ClipboardJsModule.DeniedBody, DateTimeOffset.UtcNow);
        break;
      case ClipboardJsModule.WriteResult.Cancelled:
        break;
    }
  }

  public static class CopyMessageActionSet
  {
    public sealed class Action : IBaseAction
    {
      public string Id { get; }

      public Action(string id)
      {
        Id = id;
      }
    }

    internal sealed class Handler : BaseHandler<Action>
    {
      private readonly IJSRuntime JsRuntime;

      public Handler(IStore store, IJSRuntime jsRuntime) : base(store)
      {
        JsRuntime = jsRuntime;
      }

      public override async ValueTask Handle
      (
        Action action,
        CancellationToken cancellationToken
      )
      {
        NotificationMessage? notificationMessage = NotificationState.Messages.FirstOrDefault(notificationMessage => notificationMessage.Id == action.Id);
        if (notificationMessage is null)
        {
          return;
        }

        await WriteAndConfirmAsync(NotificationState, JsRuntime, notificationMessage.Id, ClipboardText(notificationMessage), cancellationToken);
      }
    }
  }
}
