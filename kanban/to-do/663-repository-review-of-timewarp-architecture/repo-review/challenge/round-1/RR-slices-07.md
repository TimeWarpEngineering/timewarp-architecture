# RR-slices-07 by grok-4.7 (reviewer-grok)

I'll judge only RR-slices-07 against the review standards, the finding's evidence, and the cited code.

The finding claims an evidence gap on unverified feedback mail. I'll read the cited profile, submit, and mail code next.

RR-slices-07 Revise

The address is unverified, and no current sender delivers it. The question is not open, and the written remedy contradicts the rule that already answers it.

`Profile.SetEmail` stores a trimmed value that contains `@` and does not start or end with it (`profile-domain.cs:89-104`). The profile contract also runs FluentValidation `EmailAddress()` (`profile-details-contracts.cs:165-168`); `InvalidEmail_Should_FailValidation` rejects `not-an-email`. A well-formed address the account holder does not own passes both. `FindEmailAsync` returns that string and does not read `Notifications` (`profile-email-lookup-application.cs:21-35`). Nothing in the profile or mail types confirms the mailbox.

The opted-in copy includes the title and body (`submit-feedback-handler-application.cs:244-270`). Every admin reply is mailed to the same address (`reply-to-feedback-handler-application.cs:7-8`, `feedback-filer-mail-application.cs:26-45`), and status mail goes out for Planned, Completed, and Declined (`change-feedback-status-handler-application.cs:10-11,94-97`). `EmailMessage` rejects CR and LF in To and Subject because the profile email is unverified (`email-message-application.cs:8-10`). That is header safety for one recipient. `HttpAppBaseUrlAccessor` calls that recipient "the filer's own profile address" (`http-app-base-url-accessor-server.cs:21-23`), which is the stored field, not a proven mailbox.

Task 273 Results already states the rule (`kanban/done/273-add-user-feedback-filings-with-an-id-permalink-and-optional-email-copy/task.md:80-86`): a real provider needs a verified profile email or a send rate limit, because the copy would send the filer's text to any address they enter. Requirement 5 requires that message to contain the id, kind, title, body, and permalink. Task 314 reuses that sender for replies and notifying status changes and does not withdraw the gate. `IEmailSender`'s Design says a real provider replaces `UnconfiguredEmailSender` (`i-email-sender-application.cs:5-9`) and does not restate the gate.

The trigger stays constructed. Outside Development, `UnconfiguredEmailSender` is registered and throws (`mail-module-server.cs:22-28`). `DevelopmentEmailSender` has no network (`development-email-sender-server.cs:6`), and `Mail:PickupDirectory` is empty (`appsettings.Development.json:35-37`), so the send logs and returns. There is no from-address on `EmailMessage`. The abuse limiter does not cover feedback (`abuse-rate-limiting-module-server.cs:25-29`).

Leaving the filer's text out of the receipt contradicts requirement 5. Requiring a verified-address type drops the rate-limit branch the kitchen already allows.

Corrected claim: **Opportunity.** Task 273 already forbids a live provider until the profile email is verified or sends are rate-limited. The receipt still contains the title and body. Record that rule on `IEmailSender`, covering the copy, the admin reply, and notifying status changes. A verified-address type is only the verification branch.

Status: complete
