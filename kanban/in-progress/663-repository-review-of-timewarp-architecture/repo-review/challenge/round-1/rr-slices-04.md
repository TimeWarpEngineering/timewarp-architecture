# RR-slices-04 by grok-4.7 (reviewer-grok)

I'll judge only RR-slices-04 against the review standard, the finding's evidence, and the cited code.

The finding claims a mail timeout becomes a server error after the row is saved. I'll check that against the cited handlers and the mail senders.

RR-slices-04 Uphold
The catch filters and the save-then-mail order match the claim. Both sites use `catch (Exception exception) when (exception is not OperationCanceledException)`: `submit-feedback-handler-application.cs:249` and `feedback-filer-mail-application.cs:88`. Lookup and send both pass `CancellationToken.None` (`submit-feedback-handler-application.cs:237` and `:246`; `feedback-filer-mail-application.cs:77` and `:84`). `EfProfileStore.FindAsync` and `InMemoryProfileStore.FindAsync` honor that token, so an aborted HTTP request does not cancel the lookup.

On .NET 11, `HttpClient.SendAsync` documents a timeout as an `OperationCanceledException` (`System.Net.Http.xml` for 11.0.1). `TaskCanceledException` is that type, and `System.Net.Http.dll` 11.0.1 still contains `TaskCanceledException` and `net_http_request_timedout`. The filter therefore lets that exception leave after the write. `SubmitFeedback.Handler` stores the item at line 153, links it, then sends at line 163, and nothing above the catch returns the id. `ReplyToFeedback.Handler` calls `AddAdminReply` and `UpdateAsync` at lines 79–83, then `SendReplyAsync` at line 85. `FeedbackItem.File` allocates `FeedbackItemId.New()` on every call, and the feedback commands have no idempotency key, so a second submit inserts another row and a second reply appends another entry. The submit Design states the invariant this breaks: the filer always gets the id so a retry never files a duplicate (`submit-feedback-handler-application.cs:10-11`). `IEmailSender` says a send may throw and that committed work treats mail as best-effort (`i-email-sender-application.cs:8-9`).

The trigger is constructed. `MailModule` registers only `DevelopmentEmailSender` or `UnconfiguredEmailSender` (`mail-module-server.cs:22-29`). The development sender has no network timeout, and with `CancellationToken.None` its `ThrowIfCancellationRequested` does not fire. The unconfigured sender throws `InvalidOperationException`, which the filter already turns into `EmailCopySent=false` while the id is returned. No feedback test throws `TaskCanceledException`.

A sender that throws `TimeoutException`, `HttpRequestException`, or `SmtpException` is already swallowed. That leaves the `HttpClient` timeout shape the finding names. A repeated status change uses the same `TrySendAsync` and then stops on `CanChangeStatusTo` with 409, so it does not add a second status. The finding does not claim that it does.

Removing the `when` filter at both sites sends the timeout down the existing warning path and still returns the stored filing or the stored reply. The Design sentences that exclude `OperationCanceledException` are the text to correct, because those calls pass `CancellationToken.None`.

Status: complete
