# Add the inbound inbox cursor and development eml intake

Lands-with: 736

## Description

Build the inbound inbox, the mailbox cursor, the plain-text reduction, and the development `.eml` intake. No vendor SDK. `web-server` does not reference this library. No new `.template.config/template.json` symbol and no `Use*` switch.

The debate and the binding resolution are task 736, Decisions 1, 4, 5, and 6. Locate `rfc/rfc.md` with `find kanban -type f -path '*/736-rfc-inbound-email-async-human-agent-reply-loop/rfc/rfc.md'` (exactly one match). Do not re-open them.

## Checklist

- [x] Add `source/libraries/timewarp-mail-inbound/` (`PackageId` `TimeWarp.Mail.Inbound`, namespace `TimeWarp.Mail.Inbound`). Exclude that directory in the existing `(true)` modifier in `.template.config/template.json`. Do not add a symbol
- [x] Move `InboundReplyTrust` and `VerifiedPrincipalEmail` into this library so it does not reference `web-application`. If task 726-001 has already moved `platform/mail`, take the types from their new home. The verification ceremony from 736-003 compiles into this same assembly. `Issue` stays internal. Do not make it public, and do not declare `InternalsVisibleTo` for the web application or for a host feature. The library does not reference EF, Graph, MailKit, or a vendor SDK
- [x] `web-server` does not reference the library. A host adds a `ProjectReference` or `PackageReference` and an `IModule` registration
- [x] A compilation check has two results. The production caller, compiled inside `TimeWarp.Mail.Inbound`, calls `VerifiedPrincipalEmail.VerificationBoundary.Issue` and succeeds. An ordinary host feature compiled in the web application assembly, the way `Profile` is, calls `Issue` and fails. Do not make `Issue` public, and do not friend the web application, to turn the second compilation green
- [x] Record an envelope only after the transport check. A bad signature is not a row. Commit the retrieval job before acknowledging a webhook. Fetch the message after that commit, and retry a `RetrievePending` job on restart without another webhook
- [x] Store delivery evidence separately from the effect. Webhook evidence is `(provider id, event id)` and the event id is never empty. Mailbox evidence is `(mailbox id, uid validity, uid)`. The effect is one row per normalized RFC 5322 `Message-Id`. A missing `Message-Id` uses the provider event id or `(mailbox id, uid validity, uid)` and does not join another message. An unauthenticated delivery is not evidence and cannot claim that effect key. Differing bodies under one `Message-Id` do not create a second effect
- [x] `InboundReplyTrust.Reconcile` is the effect disposition. It is order-independent. A tokenless webhook must not suppress a verified mailbox `UntrustedText`. A mailbox copy must not suppress a webhook `NamedAction`. Evidence that arrives before `Consumed` can raise the disposition and must not create a second effect. `Finalizes` is true only for `NamedAction` and `UntrustedText`. `Reconcile(executed, evidence)` sets `Run` only when the new rank is strictly higher. A consumed `BrowserConfirmation` still admits `NamedAction`. A consumed `Rejected` still admits `UntrustedText`. The higher effect runs once and the consumed effect does not run again
- [x] Row states are `RetrievePending`, `Stored`, `Decided`, `Consumed`. Replay is by that state and by the disposition already consumed. `RetrievePending` retries the fetch and does not wait for another webhook. `Stored` decides and does not move the cursor. `Decided` runs the consumer when that disposition is not consumed. `Consumed` records the disposition that ran. A consumed `NamedAction` does not run again. A consumed `UntrustedText` does not create a second proposal and still admits `NamedAction`. A consumed `BrowserConfirmation` or `Rejected` stays open for a strictly higher disposition. A bounded retry that stores `Rejected` after `VerdictPending` is that explicit transition, not a rank increase
- [x] The cursor stores uid validity. A mismatch resets `last seen uid`. Advance from `Decided` or from `Consumed` when every kept attachment is durable or explicitly dropped. `VerdictPending` and `RetrievePending` and `Stored` do not advance. A crash after `Consumed` and before the cursor write still advances under that attachment rule, and does not write the bytes a second time. After a bounded retry, store `Rejected` and advance
- [x] Memory inbox when postgres is off. The cursor dies with the process. Durable rows sit behind the existing `#if postgres` gate. Do not use `IFeedbackAttachmentBlobStore`
- [x] The development `.eml` or local HTTP intake is registered only for the Development host. A missing verdict stays `Missing`. The intake does not parse `Authentication-Results` and does not invent a `Pass`. A scan that cannot prove DKIM and DMARC stays `Missing`, and `Decide` then returns `VerdictPending`
- [x] Plain-text reduction prefers the text part, does not fetch remote images, and does not decode a `data:` URI. Failure yields empty untrusted text. `UntrustedText` does not write a stage or call a mutating tool

## Notes

CrunchIt keeps tag parsing. This library does not map `[PRE CLOSE]`, `[P&L READY]`, `[Sales Tax Complete]`, or `[FINAL MONTH END REPORTS]` to a stage. A proposal a human confirms is the caller's job.

Task 731 is the durable blob port. Until it exists, a kept attachment blocks the cursor. Task 728 is the drainer. This task does not add Hangfire, TickerQ, or Wolverine.
