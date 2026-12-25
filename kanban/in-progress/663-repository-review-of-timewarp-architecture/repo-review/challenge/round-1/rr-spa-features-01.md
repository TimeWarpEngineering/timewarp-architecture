# RR-spa-features-01 by grok-4.7 (reviewer-grok)

I'll judge only RR-spa-features-01 against the review standard, the finding's evidence, and the cited code.

The finding says a failed open of item B can leave item A on screen and send the reply to A. I'll read the open-feedback handler and both item pages.

RR-spa-features-01 Revise

Corrected claim: Violation. After a filer has item A open, opening item B and getting a non-404 HTTP problem leaves A on screen under B's address, and Send reply stores the message on A. A thrown transport failure does the same on the filer page and on the admin page. Copying the admin clear does not fix that thrown path.

Trigger, produced. Open A so `CurrentResponse` is A (`feedback-state.open-feedback.cs` sets it only in `HandleSuccess`). Leave and open B. `CurrentResponse` is cleared only in `Initialize` and on HTTP 404 (`feedback-state.open-feedback.cs:85-89`). `GetRequest` does not clear it. `FeedbackItemPage.razor:59-96` renders whatever `CurrentResponse` is and posts `item.FeedbackItemId`, with no check against the route id. The server writes that id (`reply-as-filer-handler-application.cs:48-56`).

For an HTTP problem other than 404, `HandleError` leaves A in place, `LoadError` stays null, and `ProblemDetailsNotificationHandler` shows an error bar (it skips only 499). `Section` shows a spinner only while `OpenFeedback` is active (`Section.razor:45-65`), then renders A. The address is still `/Feedback/{B}`.

For a thrown transport error, `HttpApiService.GetResponse` catches only `OperationCanceledException` (`http-api-service.cs:80-89`). `ApiHandler` rethrows anything else (`api-handler.cs:87-90`). `StateTransactionBehavior` (order 300, lower means outer) restores the pre-action clone and publishes `ExceptionNotification`, which becomes an error bar. `program.cs:181-194` leaves `UseStateTransactionBehavior` at its default true and `RethrowHandlerExceptions` at its default false. `ActiveActionBehavior` completes tracking in `finally`, so the spinner ends and the restored item is shown. The filer clone still holds A. The admin clear in `GetRequest` (`feedback-admin-state.open-feedback-for-admin.cs:41-45`) is on that same action, so the rollback puts the previous admin item back, and reply, note, and status use it.

These cases do not show the wrong item. HTTP 404 clears the item and sets `LoadError`. A successful open replaces `Current`. An admin HTTP 500 keeps the clear: `Open_Of_Another_Item_Clears_The_Previous_One_When_It_Fails` expects a null current view. The admin page then stays blank because `LoadError` is set only for 404. That is a missing error, not this wrong-item bug. "Go back" destroys `FeedbackItemPage`, so `ReplyDraft` starts empty. A stale draft is a separate in-place route change: the filer page does not clear it (`OnParametersSetAsync`), and the admin page does (`FeedbackAdminItemPage.razor:58`).

The receipt line shows A's id (`FeedbackItemPage.razor:62`). The page never says that id is not the address.

Remedy: commit the clear of the open item before the load action, or turn transport exceptions into the problem path inside the handler so the transaction does not restore the previous item. On every failure, leave the current item null and set `LoadError`. Do not render a current item whose id is not the route id. The admin `GetRequest` clear plus `LoadError` only in `HandleError` fixes the filer HTTP-problem case and leaves the thrown case broken.

Recurrence: the filer analogue of the admin 500 test, plus the same test when `GetResponse` throws `HttpRequestException`.

ORACLE_RESULT: Done

Status: complete
