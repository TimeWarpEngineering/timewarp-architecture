# Add the inbound inbox cursor and development eml intake

Lands-with: 736

## Description

Build the inbound inbox, the mailbox cursor, the plain-text reduction, and the development `.eml` intake. No vendor SDK. `web-server` does not reference this library. No new `.template.config/template.json` symbol and no `Use*` switch.

The debate and the binding resolution are task 736, Decisions 1, 4, 5, and 6. Locate `rfc/rfc.md` with `find kanban -type f -path '*/736-rfc-inbound-email-async-human-agent-reply-loop/rfc/rfc.md'` (exactly one match). Do not re-open them.

## Checklist

- [ ] Add `source/libraries/timewarp-mail-inbound/` (`PackageId` `TimeWarp.Mail.Inbound`, namespace `TimeWarp.Mail.Inbound`). Exclude that directory in the existing `(true)` modifier in `.template.config/template.json`. Do not add a symbol
- [ ] Move `InboundReplyTrust` and `VerifiedPrincipalEmail` into this library so it does not reference `web-application`. If task 726-001 has already moved `platform/mail`, take the types from their new home. The library does not reference EF, Graph, MailKit, or a vendor SDK
- [ ] `web-server` does not reference the library. A host adds a `ProjectReference` or `PackageReference` and an `IModule` registration
- [ ] Record an envelope only after the transport check. A bad signature is not a row. Commit the idempotency row before acknowledging a webhook
- [ ] Deduplicate on the normalized RFC 5322 `Message-Id` for the whole app. A missing `Message-Id` uses the provider event id or `(mailbox id, uid validity, uid)` and does not share a key. Webhook dedupe is `(provider id, event id)` and the event id is never empty
- [ ] Row states are `Stored`, `Decided`, `Consumed`. A crash before `Consumed` re-drives the consumer. `Decide` runs before `Decided`. A second delivery does not create a second disposition
- [ ] The cursor stores uid validity. A mismatch resets `last seen uid`. Advance only when the row is `Decided` and every kept attachment is durable or explicitly dropped. `VerdictPending` does not advance. After a bounded retry, store `Rejected` and advance
- [ ] Memory inbox when postgres is off. The cursor dies with the process. Durable rows sit behind the existing `#if postgres` gate. Do not use `IFeedbackAttachmentBlobStore`
- [ ] The development `.eml` or local HTTP intake is registered only for the Development host. A missing verdict stays `Missing`
- [ ] Plain-text reduction prefers the text part, does not fetch remote images, and does not decode a `data:` URI. Failure yields empty untrusted text. `UntrustedText` does not write a stage or call a mutating tool

## Notes

CrunchIt keeps tag parsing. This library does not map `[PRE CLOSE]`, `[P&L READY]`, `[Sales Tax Complete]`, or `[FINAL MONTH END REPORTS]` to a stage. A proposal a human confirms is the caller's job.

Task 731 is the durable blob port. Until it exists, a kept attachment blocks the cursor. Task 728 is the drainer. This task does not add Hangfire, TickerQ, or Wolverine.
