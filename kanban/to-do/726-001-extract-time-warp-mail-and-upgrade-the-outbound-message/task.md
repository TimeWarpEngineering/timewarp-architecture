# Extract TimeWarp.Mail and upgrade the outbound message

Lands-with: 726

## Description

Move the outbound mail seam into a packable `TimeWarp.Mail` library and replace the plain-text message with the message task 726 resolved. The web app always references the library. No new `.template.config/template.json` symbol. Adapter packages, the live-sender fence, postgres rows, and the one-click endpoint are not this task.

The debate and the binding resolution are task 726, Decision 2 refined and Decision 6 refined. Locate `rfc/rfc.md` with `find kanban -type f -path '*/726-rfc-production-email/rfc/rfc.md'` (exactly one match). Do not re-open them.

## Checklist

- [ ] Add `source/libraries/timewarp-mail/` (`PackageId` `TimeWarp.Mail`, namespace `TimeWarp.Mail`) and a `UseMailPackages` switch beside `UseIdentityPackages` in root `Directory.Build.props`
- [ ] Dual `ProjectReference` / `PackageReference` on `web-application` and `web-server`. `web-server.csproj` does not reference identity today; do not copy that absence
- [ ] Exclude `source/libraries/timewarp-mail/**` from the template pack in the existing `(true)` modifier in `.template.config/template.json`. Do not add a symbol
- [ ] Add `PackageVersion Include="TimeWarp.Mail" Version="$(TimeWarpPlatformVersion)"` in root `Directory.Packages.props`. `TimeWarpStampPlatformPins` replaces every `Version="$(TimeWarpPlatformVersion)"` in that file and does not read `PlatformPinIncludeFragments`. Add `TimeWarp.Mail` to that fragment list and raise `PlatformPinCount` from 11 in the same change so smoke validation counts the pin. `platform-pin-rules-tests` stays the regression check
- [ ] Add the project to `timewarp-architecture.slnx`. Remove the moved files from the web compile glob so they are not compiled twice
- [ ] Make `MailModule` public. Keep `HttpAppBaseUrlAccessor` in the host. Keep the library free of EF, UI, `Microsoft.AspNetCore.App`, MailKit, and Graph
- [ ] Replace `EmailMessage` with an immutable message: one addr-spec recipient, subject, text body, required `MailCategory` (`Transactional`, `Announcement`, `Lifecycle`), optional HTML, attachments, `ReplyTo`, `MessageId`, `InReplyTo`, `References`, and a custom-header bag. Do not add a second category enum
- [ ] Reject CR and LF on every header field. Reject a custom header that replaces `From`, `To`, `Cc`, `Bcc`, `Subject`, `Date`, `MIME-Version`, `Content-Type`, or `Content-Transfer-Encoding`. Reject `List-Unsubscribe` and `List-Unsubscribe-Post` in the custom bag
- [ ] Keep the bare addr-spec guard task 726 added: one `@`, a dot-atom on each side, and rejection of comma, semicolon, angle brackets, a second `@`, and every Unicode whitespace character, including a non-breaking space. Move `MailCategory` and `NonTransactionalSendGuard` with the library
- [ ] `SendAsync` returns `EmailSendResult` (`Accepted`, `Fenced`, `Suppressed`) and the `MessageId` used on the wire. Transport failure still throws. `Accepted` includes the development sender's log-only completion when `PickupDirectory` is empty
- [ ] Update `TrySendCopyAsync`, `SendReplyAsync`, and `SendStatusChangeAsync` so only `Accepted` counts as sent. A test shows `Fenced` and `Suppressed` leave the stored filing in place and report the mail as not sent
- [ ] Add `RecipientPreferences` (language, culture, time zone id, calendar id) and an `EmailTemplate<TModel>` function of `(model, preferences)`. Templates do not read `CultureInfo.CurrentCulture` or a Blazor circuit. Task 665's catalog is not required
- [ ] Add `IEmailSuppressionStore` and `IEmailOptOutStore` with in-memory implementations and an explicit durability flag in the style of `IProtectedSecretStore.StorageAvailable`. Memory is not durable. No EF mapping in this task
- [ ] From-address stays on mail options, not on `EmailMessage`. The development pickup keeps `From: no-reply@localhost`

## Notes

Feedback copy, reply, and status notices are `Transactional`. `MailOptions` still has no vendor fields. `MailModule` registers only the development sender and the unconfigured sender; it does not name Resend or SMTP.

`sourceName` is `TimeWarp.Architecture`. A namespace under that prefix would be rewritten in generated apps and would not match this package. `TimeWarp.Mail` is the namespace that survives packing.

## Depends on

None. Tasks 726-002 and 726-003 start from this library.
