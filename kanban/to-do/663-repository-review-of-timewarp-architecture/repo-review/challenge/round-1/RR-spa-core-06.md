# RR-spa-core-06 by grok-4.7 (reviewer-grok)

I'll judge only RR-spa-core-06 against the review rubric, the finding's evidence, and the cited code.

The finding says the clipboard wait mutates a state object the store may already have replaced. I'll trace `WriteAndConfirmAsync`, `MarkCopied`, and how TimeWarp.State clones state.

RR-spa-core-06 Revise

The loss is real, and only when another `NotificationState` action runs during the clipboard await. A message that arrives through a notification handler does not cause it, so the written trigger and the recurrence test both name a case that still shows the tick or the warning.

`WriteAndConfirmAsync` awaits `ClipboardJsModule.TryWriteTextAsync`, then calls `MarkCopied` or `AddMessage` on the `NotificationState` instance it was given (`notification-state.copy-message.cs:47-56`). Both handlers pass `NotificationState` in before that await (`notification-state.copy-message.cs:93`, `notification-state.copy-message-bar.cs:54`). That property is a live getter, `Store.GetState<NotificationState>()` (`state-access-source-generator.cs:85`), but the argument is evaluated once, so the helper keeps the pre-await instance.

`StateTransactionBehavior` clones the action's state and `SetState`s the clone before the handler runs (`state-transaction-behavior.cs:83-110`). It is on by default, and this app's `CloneState` test shows the stored instance changes. Actions are not serialized. The clone builds a new `List`, so a later `AddMessage` on the old list is not the list the shell reads. `CopiedMessageId` is a field on the state object, so `MarkCopied` on the old object is invisible too.

Counterexample. `ProblemDetailsNotificationHandler`, `OutcomeNotificationHandler`, and `ExceptionNotificationHandler` call `store.GetState<NotificationState>().AddMessage` on whatever instance is live and do not send an action. If that is all that happens while the clipboard call is pending, the copy handler still holds the live instance and the tick or the warning remains. "Another message arrives" is that path. The other copy handlers already assign their own state after the await (`application-state.copy-assembly-info.cs:50-53` and the profile and agent-links copies), which is why they do not have this hole.

The produced overlap is another `NotificationState` action. `MessageBars` posts `ExpireMessages` through `InvokeAsync` (`MessageBars.razor:74-84`), including with no delay when the expiry is already due. A second copy, dismiss, navigation clear, `AddNotification`, or `ReportProblem` does the same replacement. A stalled clipboard permission prompt on Server is the long window and comes back `Denied` (`clipboard-js-module.cs:10-12`). A short granted write can still overlap a due expiry because the await yields the dispatcher.

Impact stays small. The clipboard write has already succeeded or failed. The person sees no "Copied" tick, or no "Couldn't copy" bar, only when the store no longer holds this action's clone. The remedy is right for that case: after the await, read `NotificationState` from the store and change that instance. Keep the pre-await read that copies the row text and ignores an unknown id. A later action that then throws can still restore the snapshot it took at its start and drop this in-place write. `ExpireMessages` and the other actions above return without throwing, so that does not defeat the fix.

Corrected claim: Violation. The "Copied" tick or the "Couldn't copy" warning is written onto a `NotificationState` instance the store has already replaced.

Trigger (produced). `CopyMessage` or `CopyMessageBar` is inside `TryWriteTextAsync`, and the dispatcher runs another `NotificationState` action: `ExpireMessages`, a second copy, `DismissMessage`, `ClearOnNavigation`, `AddNotification`, or `ReportProblem`. A stalled permission prompt is the long window. A published problem, outcome, or exception notification is not this trigger.

Impact. The copy itself has succeeded or failed. The shell reads the replacement, so the person sees no tick or no warning. Small.

Fix. Await the clipboard first, then read `NotificationState` from the store and change that instance. Leave the pre-await row lookup as it is.

Recurrence. A handler test that dispatches `ExpireMessages` or `AddNotification` while `TryWriteTextAsync` is pending and expects the tick or the warning on the store's current `NotificationState`. Publishing a notification, or calling `AddMessage` on the captured instance, does not reproduce it.

Status: complete
