#region Purpose
// Every page-local message bar copies through the shared MessageBar control.
// CopyMessageBar writes the bar's text, confirms with the "Copied" icon swap, and reports a
// clipboard failure as a Warning bar; the control's Copy button dispatches it.
#endregion

#region Design
// Same C-create in-proc shape and doubles as CopyMessage_Should_ (notification-copy-test-
// doubles.cs). The control test renders MessageBar with ChildContent (an input standing in for
// the passkey nickname draft) and ActionsTemplate (a Save button), so it proves Copy writes only
// Title and Body, keeps the bar's own action working, and swaps its label to "Copied" (read from
// the diff, because a fresh host would be a new bar with a new id). The design-system test
// clicks each of MessageBarsSample's four Copy buttons and checks each copies its own bar.
// RemoveExpired clears Copied only when CopiedUntil passes or the copied row itself expires; the
// two expiry tests add a backdated Success row so it dismisses before CopiedUntil and each branch
// is reached on its own.
#endregion

namespace NotificationCopy_;

using static TimeWarp.Architecture.Features.NotificationState;

[TestTag("Integration")]
internal class CopyMessageBar_Should_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<CopyMessageBar_Should_>();

  private const string SampleTitle = "Setup needs attention";
  private const string SampleBody = "Microsoft 365 is not wired.";

  public static Task Format_Title_Only_When_Body_Is_Empty()
  {
    ClipboardText("Name this passkey", string.Empty).ShouldBe("Name this passkey");
    ClipboardText("Name this passkey", "  ").ShouldBe("Name this passkey");
    ClipboardText("Session expired", "Session expired, sign in with Microsoft 365 again.")
      .ShouldBe("Session expired\n\nSession expired, sign in with Microsoft 365 again.");
    return Task.CompletedTask;
  }

  public static async Task Write_Title_And_Body_To_Clipboard_And_Confirm_Until_Expiry()
  {
    using CopySpa copySpa = new(clipboardThrows: false);
    using SpaTestScope spaTestScope = SpaTestScope.Create(copySpa);

    await spaTestScope.Send(new CopyMessageBarActionSet.Action("bar-1", SampleTitle, SampleBody));

    copySpa.RecordingJsRuntime.ImportedSpecifier.ShouldBe(ClipboardJsModule.Specifier);
    copySpa.RecordingJsRuntime.RecordingModule.Calls.ShouldBe([(ClipboardJsModule.WriteTextExport, $"{SampleTitle}\n\n{SampleBody}")]);
    NotificationState notificationState = spaTestScope.Store.GetState<NotificationState>();
    notificationState.CopiedMessageId.ShouldBe("bar-1");
    notificationState.CopiedUntil.ShouldNotBeNull();
    notificationState.NextExpiry.ShouldBe(notificationState.CopiedUntil);
    notificationState.Messages.ShouldBeEmpty("a successful copy adds no bar");

    await spaTestScope.Send(new ExpireMessagesActionSet.Action(notificationState.CopiedUntil.Value + TimeSpan.FromSeconds(1)));
    notificationState = spaTestScope.Store.GetState<NotificationState>();
    notificationState.CopiedMessageId.ShouldBeNull();
    notificationState.NextExpiry.ShouldBeNull();
  }

  public static async Task Keep_Confirmation_Through_An_Earlier_Expiry_Pass()
  {
    using CopySpa copySpa = new(clipboardThrows: false);
    using SpaTestScope spaTestScope = SpaTestScope.Create(copySpa);
    await spaTestScope.Send(new CopyMessageBarActionSet.Action("bar-1", SampleTitle, SampleBody));
    DateTimeOffset copiedUntil = spaTestScope.Store.GetState<NotificationState>().CopiedUntil!.Value;

    await spaTestScope.Send(new ExpireMessagesActionSet.Action(copiedUntil - TimeSpan.FromSeconds(1)));

    spaTestScope.Store.GetState<NotificationState>().CopiedMessageId.ShouldBe("bar-1");
  }

  public static async Task Clear_Confirmation_When_The_Copied_Row_Expires_First()
  {
    using CopySpa copySpa = new(clipboardThrows: false);
    using SpaTestScope spaTestScope = SpaTestScope.Create(copySpa);
    NotificationMessage rowNotificationMessage = AddSuccessRowNearItsExpiry(spaTestScope);

    await spaTestScope.Send(new CopyMessageActionSet.Action(rowNotificationMessage.Id));
    NotificationState notificationState = spaTestScope.Store.GetState<NotificationState>();
    notificationState.CopiedMessageId.ShouldBe(rowNotificationMessage.Id);
    rowNotificationMessage.AutoDismissAt!.Value.ShouldBeLessThan(notificationState.CopiedUntil!.Value, "the row expires while Copied still shows");

    await spaTestScope.Send(new ExpireMessagesActionSet.Action(rowNotificationMessage.AutoDismissAt.Value));

    notificationState = spaTestScope.Store.GetState<NotificationState>();
    notificationState.Messages.ShouldBeEmpty();
    notificationState.CopiedMessageId.ShouldBeNull("the copied row is gone, so its confirmation goes with it");
  }

  public static async Task Keep_Page_Bar_Confirmation_When_An_Unrelated_Row_Expires()
  {
    using CopySpa copySpa = new(clipboardThrows: false);
    using SpaTestScope spaTestScope = SpaTestScope.Create(copySpa);
    await spaTestScope.Send(new CopyMessageBarActionSet.Action("bar-1", SampleTitle, SampleBody));
    NotificationMessage rowNotificationMessage = AddSuccessRowNearItsExpiry(spaTestScope);
    rowNotificationMessage.AutoDismissAt!.Value.ShouldBeLessThan(spaTestScope.Store.GetState<NotificationState>().CopiedUntil!.Value);

    await spaTestScope.Send(new ExpireMessagesActionSet.Action(rowNotificationMessage.AutoDismissAt.Value));

    NotificationState notificationState = spaTestScope.Store.GetState<NotificationState>();
    notificationState.Messages.ShouldBeEmpty("the Success row auto-dismissed");
    notificationState.CopiedMessageId.ShouldBe("bar-1", "another row expiring leaves the page bar's Copied in place");
  }

  public static async Task Report_Warning_When_Clipboard_Rejects()
  {
    using CopySpa copySpa = new(clipboardThrows: true);
    using SpaTestScope spaTestScope = SpaTestScope.Create(copySpa);

    await spaTestScope.Send(new CopyMessageBarActionSet.Action("bar-1", SampleTitle, SampleBody));

    copySpa.RecordingJsRuntime.RecordingModule.Calls.Count.ShouldBe(1);
    NotificationState notificationState = spaTestScope.Store.GetState<NotificationState>();
    notificationState.CopiedMessageId.ShouldBeNull();
    NotificationMessage warningNotificationMessage = notificationState.Messages.ShouldHaveSingleItem();
    warningNotificationMessage.MessageBarIntent.ShouldBe(MessageBarIntent.Warning);
    warningNotificationMessage.Title.ShouldBe(CopyFailedTitle);
    warningNotificationMessage.Body.ShouldBe(ClipboardJsModule.DeniedBody);
  }

  public static async Task Report_Warning_When_Clipboard_Times_Out()
  {
    using CopySpa copySpa = new(clipboardThrows: false, clipboardTimesOut: true);
    using SpaTestScope spaTestScope = SpaTestScope.Create(copySpa);

    await spaTestScope.Send(new CopyMessageBarActionSet.Action("bar-1", SampleTitle, string.Empty));

    NotificationState notificationState = spaTestScope.Store.GetState<NotificationState>();
    notificationState.CopiedMessageId.ShouldBeNull();
    notificationState.Messages.ShouldHaveSingleItem("a timeout is a Warning, not a pipeline Error bar").Title.ShouldBe(CopyFailedTitle);
  }

  public static async Task Copy_Button_Dispatches_CopyMessageBar_Beside_The_Bar_Actions()
  {
    using CopySpa copySpa = new(clipboardThrows: false);
    using SpaTestScope spaTestScope = SpaTestScope.Create(copySpa);
    bool saved = false;

    await using ClickRenderer clickRenderer = new(spaTestScope.ServiceProvider);
    await clickRenderer.RenderAsync<MessageBar>
    (
      new Dictionary<string, object?>
      {
        [nameof(MessageBar.Intent)] = MessageBarIntent.Info,
        [nameof(MessageBar.Title)] = "Name this passkey",
        [nameof(MessageBar.ChildContent)] = (RenderFragment)(renderTreeBuilder =>
        {
          renderTreeBuilder.OpenElement(0, "input");
          renderTreeBuilder.AddAttribute(1, "value", "My laptop");
          renderTreeBuilder.AddAttribute(2, "data-qa", "NicknameDraft");
          renderTreeBuilder.CloseElement();
        }),
        [nameof(MessageBar.ActionsTemplate)] = (RenderFragment)(renderTreeBuilder => SaveButton(renderTreeBuilder, () => saved = true))
      }
    );

    clickRenderer.Labels["MessageBarCopy"].ShouldBe("Copy message");
    clickRenderer.ClickHandlers.ShouldContainKey("Save", "the bar's own action renders beside Copy");

    await clickRenderer.ClickAsync("MessageBarCopy");

    copySpa.RecordingJsRuntime.RecordingModule.Calls.ShouldBe([(ClipboardJsModule.WriteTextExport, "Name this passkey")], "the nickname draft is not copied");
    spaTestScope.Store.GetState<NotificationState>().CopiedMessageId.ShouldNotBeNull();
    clickRenderer.UpdatedLabels.ShouldContain("Copied", "the bar swaps to the Copied confirmation");

    await clickRenderer.ClickAsync("Save");
    saved.ShouldBeTrue("Copy leaves the bar's own action working");
  }

  public static async Task Copy_Each_Design_System_Sample_Bar()
  {
    using CopySpa copySpa = new(clipboardThrows: false);
    using SpaTestScope spaTestScope = SpaTestScope.Create(copySpa);
    string[] expected =
    [
      "Success\n\nOperation completed successfully.",
      "Error\n\nSomething went wrong — you can select and copy this text.",
      "Warning\n\nProceed with caution.",
      "Information\n\nHelpful context that does not require immediate action."
    ];

    for (int index = 0; index < expected.Length; index++)
    {
      await using ClickRenderer clickRenderer = new(spaTestScope.ServiceProvider);
      await clickRenderer.RenderAsync<MessageBarsSample>();
      clickRenderer.AllClickHandlers["MessageBarCopy"].Count.ShouldBe(expected.Length);

      await clickRenderer.ClickAsync("MessageBarCopy", index);

      copySpa.RecordingJsRuntime.RecordingModule.Calls[^1].ShouldBe((ClipboardJsModule.WriteTextExport, expected[index]));
    }

    copySpa.RecordingJsRuntime.RecordingModule.Calls.Count.ShouldBe(expected.Length);
  }

  private static NotificationMessage AddSuccessRowNearItsExpiry(SpaTestScope spaTestScope)
  {
    NotificationState notificationState = spaTestScope.Store.GetState<NotificationState>();
    DateTimeOffset addedAt = DateTimeOffset.UtcNow - SuccessAutoDismissInterval + TimeSpan.FromSeconds(1);
    notificationState.AddMessage(MessageBarIntent.Success, "Saved", body: null, addedAt);
    return notificationState.Messages.ShouldHaveSingleItem();
  }

  private static void SaveButton(RenderTreeBuilder renderTreeBuilder, Action onClick)
  {
    renderTreeBuilder.OpenElement(0, "button");
    renderTreeBuilder.AddAttribute(1, "data-qa", "Save");
    renderTreeBuilder.AddAttribute(2, "onclick", onClick);
    renderTreeBuilder.AddContent(3, "Save");
    renderTreeBuilder.CloseElement();
  }
}
