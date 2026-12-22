#region Purpose
// CopyMessage writes a bar's text to the clipboard, confirms with an icon swap, and
// reports a clipboard failure as a Warning bar; the MessageBars Copy button dispatches it.
#endregion

#region Design
// C-create in-proc ServiceProvider (TimeWarp.State + ClientPipeline), same shape as
// SignOut_Should_: the closed-box Aspire host cannot observe IJSRuntime calls. The clipboard is
// an externality, so IJSRuntime is a recording fake (import → module → "WriteText"); throwing a
// JSException from the module stands in for a denied clipboard, and a TaskCanceledException
// for a JS-interop timeout.
// The dispatch test renders MessageBars on ClickRenderer, a minimal Renderer that records each
// element's onclick handler id by data-qa and fires it with DispatchEventAsync (no bUnit in this
// repo). Clicking MessageBarCopy must reach the fake clipboard through the real pipeline, which
// proves the button dispatches CopyMessage rather than calling the clipboard itself.
// The doubles live in notification-copy-test-doubles.cs, shared with CopyMessageBar_Should_.
#endregion

namespace NotificationCopy_;

using static TimeWarp.Architecture.Features.NotificationState;

[TestTag("Integration")]
internal class CopyMessage_Should_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<CopyMessage_Should_>();

  public static Task Format_Title_Only_When_There_Is_No_Body()
  {
    NotificationMessage notificationMessage = new("id", MessageBarIntent.Error, "Passkey rejected.", null, null);

    ClipboardText(notificationMessage).ShouldBe("Passkey rejected.");
    return Task.CompletedTask;
  }

  public static Task Format_Title_Blank_Line_Body()
  {
    NotificationMessage notificationMessage =
      new("id", MessageBarIntent.Error, "Already on this account", "This passkey is already on this account.", null);

    ClipboardText(notificationMessage).ShouldBe("Already on this account\n\nThis passkey is already on this account.");
    return Task.CompletedTask;
  }

  public static async Task Write_Title_And_Body_To_Clipboard_And_Confirm_Until_Expiry()
  {
    using CopySpa copySpa = new(clipboardThrows: false);
    using SpaTestScope spaTestScope = SpaTestScope.Create(copySpa);
    await spaTestScope.Send(new AddNotificationActionSet.Action(MessageBarIntent.Error, "Save failed", "The server is unavailable."));
    string id = spaTestScope.Store.GetState<NotificationState>().Messages[0].Id;

    await spaTestScope.Send(new CopyMessageActionSet.Action(id));

    copySpa.RecordingJsRuntime.ImportedSpecifier.ShouldBe(ClipboardJsModule.Specifier);
    copySpa.RecordingJsRuntime.RecordingModule.Calls.ShouldBe([(ClipboardJsModule.WriteTextExport, "Save failed\n\nThe server is unavailable.")]);
    NotificationState notificationState = spaTestScope.Store.GetState<NotificationState>();
    notificationState.CopiedMessageId.ShouldBe(id);
    notificationState.CopiedUntil.ShouldNotBeNull();
    notificationState.NextExpiry.ShouldBe(notificationState.CopiedUntil);
    notificationState.Messages.Count.ShouldBe(1, "a successful copy adds no bar");

    await spaTestScope.Send(new ExpireMessagesActionSet.Action(notificationState.CopiedUntil.Value + TimeSpan.FromSeconds(1)));
    notificationState = spaTestScope.Store.GetState<NotificationState>();
    notificationState.CopiedMessageId.ShouldBeNull();
    notificationState.NextExpiry.ShouldBeNull();
    notificationState.Messages.Count.ShouldBe(1);
  }

  public static async Task Report_Warning_When_Clipboard_Rejects()
  {
    using CopySpa copySpa = new(clipboardThrows: true);
    using SpaTestScope spaTestScope = SpaTestScope.Create(copySpa);
    await spaTestScope.Send(new AddNotificationActionSet.Action(MessageBarIntent.Error, "Save failed"));
    string id = spaTestScope.Store.GetState<NotificationState>().Messages[0].Id;

    await spaTestScope.Send(new CopyMessageActionSet.Action(id));

    copySpa.RecordingJsRuntime.RecordingModule.Calls.Count.ShouldBe(1);
    NotificationState notificationState = spaTestScope.Store.GetState<NotificationState>();
    notificationState.CopiedMessageId.ShouldBeNull();
    notificationState.Messages.Count.ShouldBe(2);
    NotificationMessage warningNotificationMessage = notificationState.Messages.Single(notificationMessage => notificationMessage.MessageBarIntent == MessageBarIntent.Warning);
    warningNotificationMessage.Title.ShouldBe(CopyFailedTitle);
    warningNotificationMessage.Body.ShouldBe(ClipboardJsModule.DeniedBody);
  }

  public static async Task Report_Warning_When_Clipboard_Times_Out()
  {
    using CopySpa copySpa = new(clipboardThrows: false, clipboardTimesOut: true);
    using SpaTestScope spaTestScope = SpaTestScope.Create(copySpa);
    await spaTestScope.Send(new AddNotificationActionSet.Action(MessageBarIntent.Error, "Save failed"));
    string id = spaTestScope.Store.GetState<NotificationState>().Messages[0].Id;

    await spaTestScope.Send(new CopyMessageActionSet.Action(id));

    NotificationState notificationState = spaTestScope.Store.GetState<NotificationState>();
    notificationState.CopiedMessageId.ShouldBeNull();
    notificationState.Messages.Count.ShouldBe(2, "a timeout is a Warning, not a pipeline Error bar");
    notificationState.Messages.Single(notificationMessage => notificationMessage.MessageBarIntent == MessageBarIntent.Warning).Title.ShouldBe(CopyFailedTitle);
    notificationState.Messages.ShouldNotContain(notificationMessage => notificationMessage.MessageBarIntent == MessageBarIntent.Error && notificationMessage.Title != "Save failed");
  }

  public static async Task Ignore_Unknown_Id()
  {
    using CopySpa copySpa = new(clipboardThrows: false);
    using SpaTestScope spaTestScope = SpaTestScope.Create(copySpa);

    await spaTestScope.Send(new CopyMessageActionSet.Action("gone"));

    copySpa.RecordingJsRuntime.RecordingModule.Calls.ShouldBeEmpty();
    spaTestScope.Store.GetState<NotificationState>().Messages.ShouldBeEmpty();
  }

  public static async Task Copy_Button_Dispatches_CopyMessage()
  {
    using CopySpa copySpa = new(clipboardThrows: false);
    using SpaTestScope spaTestScope = SpaTestScope.Create(copySpa);
    await spaTestScope.Send(new AddNotificationActionSet.Action(MessageBarIntent.Info, "Heads up", "Details here."));

    await using ClickRenderer clickRenderer = new(spaTestScope.ServiceProvider);
    await clickRenderer.RenderAsync<MessageBars>();

    clickRenderer.Labels["MessageBarCopy"].ShouldBe("Copy message");
    copySpa.RecordingJsRuntime.RecordingModule.Calls.ShouldBeEmpty();

    await clickRenderer.ClickAsync("MessageBarCopy");

    copySpa.RecordingJsRuntime.RecordingModule.Calls.ShouldBe([(ClipboardJsModule.WriteTextExport, "Heads up\n\nDetails here.")]);
    spaTestScope.Store.GetState<NotificationState>().CopiedMessageId.ShouldNotBeNull();

    await using ClickRenderer freshClickRenderer = new(spaTestScope.ServiceProvider);
    await freshClickRenderer.RenderAsync<MessageBars>();
    freshClickRenderer.Labels["MessageBarCopy"].ShouldBe("Copied", "the copied row swaps to the Copied confirmation");
  }
}
