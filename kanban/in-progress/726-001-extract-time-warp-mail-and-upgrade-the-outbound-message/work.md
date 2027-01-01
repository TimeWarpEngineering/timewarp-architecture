## Session
Fri Jan  1 11:56:30 UTC 2027
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2027-01-01T12:28:49Z
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2027-01-01T12:33:48Z
- Conflict: verify found origin/master (cc9301d99) conflicting in kanban/in-progress/736-rfc-inbound-email-async-human-agent-reply-loop/task.md; implement merges that commit and resolves (try 1 of 2) — 2027-01-01T12:28:53Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session aa3a618e-ae7c-4b60-8e00-53a7b3dc4fd4, max-turns 200, artifacts verdict.json — 2027-01-01T12:37:14Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2027-01-01T12:52:06Z
## Goal (implementer restatement)
Move the outbound mail seam into a packable `TimeWarp.Mail` library and replace the plain-text message with the message task 726 resolved. The web app always references the library. No new `.template.config/template.json` symbol. Adapter packages, the live-sender fence, postgres rows, and the one-click endpoint are not this task.
- Add `source/libraries/timewarp-mail/` (`PackageId` `TimeWarp.Mail`, namespace `TimeWarp.Mail`) and a `UseMailPackages` switch beside `UseIdentityPackages` in root `Directory.Build.props`
- Dual `ProjectReference` / `PackageReference` on `web-application` and `web-server`. `web-server.csproj` does not reference identity today; do not copy that absence
- Exclude `source/libraries/timewarp-mail/**` from the template pack in the existing `(true)` modifier in `.template.config/template.json`. Do not add a symbol
- Add `PackageVersion Include="TimeWarp.Mail" Version="$(TimeWarpPlatformVersion)"` in root `Directory.Packages.props`. `TimeWarpStampPlatformPins` replaces every `Version="$(TimeWarpPlatformVersion)"` in that file and does not read `PlatformPinIncludeFragments`. Add `TimeWarp.Mail` to that fragment list and raise `PlatformPinCount` from 11 in the same change so smoke validation counts the pin. `platform-pin-rules-tests` stays the regression check
- Add the project to `timewarp-architecture.slnx`. Remove the moved files from the web compile glob so they are not compiled twice
- Make `MailModule` public. Keep `HttpAppBaseUrlAccessor` in the host. Keep the library free of EF, UI, `Microsoft.AspNetCore.App`, MailKit, and Graph
- Replace `EmailMessage` with an immutable message: one addr-spec recipient, subject, text body, required `MailCategory` (`Transactional`, `Announcement`, `Lifecycle`), optional HTML, attachments, `ReplyTo`, `MessageId`, `InReplyTo`, `References`, and a custom-header bag. Do not add a second category enum
- Reject CR and LF on every header field. Reject a custom header that replaces `From`, `To`, `Cc`, `Bcc`, `Subject`, `Date`, `MIME-Version`, `Content-Type`, or `Content-Transfer-Encoding`. Reject `List-Unsubscribe` and `List-Unsubscribe-Post` in the custom bag
- Keep the bare addr-spec guard task 726 added: one `@`, a dot-atom on each side, and rejection of comma, semicolon, angle brackets, a second `@`, and every Unicode whitespace character, including a non-breaking space. Move `MailCategory` and `NonTransactionalSendGuard` with the library
- `SendAsync` returns `EmailSendResult` (`Accepted`, `Fenced`, `Suppressed`) and the `MessageId` used on the wire. Transport failure still throws. `Accepted` includes the development sender's log-only completion when `PickupDirectory` is empty
- Update `TrySendCopyAsync`, `SendReplyAsync`, and `SendStatusChangeAsync` so only `Accepted` counts as sent. A test shows `Fenced` and `Suppressed` leave the stored filing in place and report the mail as not sent
- Add `RecipientPreferences` (language, culture, time zone id, calendar id) and an `EmailTemplate<TModel>` function of `(model, preferences)`. Templates do not read `CultureInfo.CurrentCulture` or a Blazor circuit. Task 665's catalog is not required
- Add `IEmailSuppressionStore` and `IEmailOptOutStore` with in-memory implementations and an explicit durability flag in the style of `IProtectedSecretStore.StorageAvailable`. Memory is not durable. No EF mapping in this task
- From-address stays on mail options, not on `EmailMessage`. The development pickup keeps `From: no-reply@localhost`
Feedback copy, reply, and status notices are `Transactional`. `MailOptions` still has no vendor fields. `MailModule` registers only the development sender and the unconfigured sender; it does not name Resend or SMTP.
`sourceName` is `TimeWarp.Architecture`. A namespace under that prefix would be rewritten in generated apps and would not match this package. `TimeWarp.Mail` is the namespace that survives packing.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5
- Round 2: Done
## Notes

- Task 726 decisions 2 and 6 govern the extraction. The HTTP accessor and its registration stay in web-server. The sender uses its own private data classification with the host's fallback erasing redactor.
- The generated app excludes the library via the same template modifier as identity. Verified that SmokeDefault has no source/libraries/timewarp-mail and that both web projects resolve TimeWarp.Mail/2.0.0-smoke as a package. The template archive contains source before the generation modifier runs, as it does for identity.
- The mail nuspec depends on TimeWarp.Modules, Microsoft.Extensions.Options.ConfigurationExtensions and Microsoft.Extensions.Telemetry.Abstractions. Live delivery, suppression enforcement and database persistence remain with the follow-up tasks.
- The existing twelve packages had already shipped at v2.0.0-beta.55. Advanced only the shared source version to 2.0.0-beta.56. No release was cut.

## Results

Extracted TimeWarp.Mail and wired both web projects to use its source in this repository and its package in generated apps. The immutable message validates headers and addresses, snapshots attachments, and supports HTML and threading. Development sends return the pickup message ID and retain log redaction. Feedback receipts, replies and status updates count only accepted sends and preserve saved changes on a refusal. The package includes typed templates and replaceable, non-durable suppression and opt-out stores.

### How to validate

Smoke with the commands below. Expect a clean build, saved feedback with false delivery flags for both refusal outcomes, matching pickup IDs, erased recipient and body values, and generated apps using the mail package.

- `./bin/dev build` passed with 0 warnings and 0 errors after fixing naming, null checks, invariant formatting, the unused host import and test file lengths.
- `./bin/dev test <files>` ran the following files together. Eleven selections passed on the first run. The mail runfile passed on its isolated retry.
- `./bin/dev test source/container-apps/web/platform/mail/non-transactional-send-guard-tests.cs` passed after correcting CA1859 on two store locals.
- `source/container-apps/web/features/feedback/feedback-filing-tests.cs` passed.
- `source/container-apps/web/features/feedback/feedback-admin-tests.cs` passed.
- `source/container-apps/web/features/feedback/feedback-triage-tests.cs` passed.
- `source/container-apps/web/features/feedback/feedback-attachment-tests.cs` passed.
- `source/container-apps/web/features/feedback/feedback-attachment-submit-tests.cs` passed.
- `tests/container-apps/web/web-server-integration-tests/features/mail/development-email-sender-redaction-tests.cs` passed.
- `tests/container-apps/web/web-server-integration-tests/features/mail/http-app-base-url-accessor-tests.cs` passed.
- `tests/tools/dev-cli-tests/platform-pin-rules-tests.cs` passed.
- `tests/tools/dev-cli-tests/release-packages-tests.cs` passed.
- feedback-triage-world-tests.cs and feedback-attachment-world-tests.cs have no standalone JARIBU_MULTI guard. Their including runfiles passed above. The integration and dev-cli files are project tests run through dev test class selection. The integration global-usings.cs was compiled with its project.
- `./bin/dev check-version` passed with all 13 package IDs at the new source version.
- `./bin/dev template-smoke` passed SmokeDefault including generated CLI, standalone tests and Jaribu suites, and built SmokeNoPostgres.
- `ganda repo audit --fix` passed 48 checks with zero failures and six warnings, including package-pin-currency for the unpublished TimeWarp.Mail package.

#### Verify fix pass

- Integrated origin/master at cc9301d99 into the task branch. Compared all eight task 736 checklist entries after normalizing checkmarks and confirmed identical text. Kept the completed entries in the in-progress kitchen.
- `./bin/dev build` passed with 0 warnings and 0 errors.
- No test files changed, were named in the finding, or cover this kanban checklist. Smoke with `git diff --exit-code cc9301d99 -- kanban/in-progress/736-*/task.md` and expect no differences.
- `ganda repo audit --fix` passed 48 checks with 0 failures and 6 warnings.

#### Round 1 review fixes

Added Mail and its three dependency edges to the architecture model (M1). Excluded the mail library from the shipped analyzer inventory and checked library exclusions against template.json (M2). Removed stale release and pin counts (M3), documented the From options and fixed development identity (M4), and registered separate message, memory store and guard test classes (M5). M6 remains marked wontfix for this round.

Smoke with the following commands. Expect no refused project edges, no excluded library in the shipped inventory, and passing message, store and unsubscribe tests.

- `dotnet run --file tools/dev-cli/dev.cs -- self-install` installed the changed CLI.
- `./bin/dev build` passed with 0 warnings and 0 errors.
- `./bin/dev test source/container-apps/web/platform/mail/non-transactional-send-guard-tests.cs tests/tools/dev-cli-tests/analyzer-exception-inventory-tests.cs` passed both selections.
- `source/container-apps/web/platform/mail/non-transactional-send-guard-tests.cs` passed as a standalone runfile.
- `tests/tools/dev-cli-tests/analyzer-exception-inventory-tests.cs` passed through project class selection. It has no standalone JARIBU_MULTI guard.
- `./bin/dev test --project architecture-conformance-tests` passed. The project exercises `architecture-package-model.cs`, which has no standalone JARIBU_MULTI guard.
- `ganda repo audit --fix` passed 48 checks with 0 failures and 6 warnings, including the unpublished TimeWarp.Mail pin.

### Review disposition

- Outcome: accepted-exceptions, 0 open findings after 2 rounds. Roster: general (effort 3 in round 1, effort 2 in round 2).
- Final counts: bug 1 fixed; suggestion 1 fixed; nit 3 fixed, 1 wontfix.
- M6 (nit, wontfix, decided by the reviewer): a blank `Mail:FromAddress` or `Mail:FromDisplayName` throws when options bind. Constructed trigger: no appsettings file sets either key. Task 726-003 covers the From settings for the live adapters.
- Trail: `review/review-framework.md`, `review/round-1/merged.md`, `review/round-2/merged.md`.
