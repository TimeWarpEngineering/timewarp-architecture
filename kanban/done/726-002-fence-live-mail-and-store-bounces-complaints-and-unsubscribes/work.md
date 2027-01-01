## Session

Implement oracle for 726-002 in the claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2027-01-01T13:50:48Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 04ef85f6-3516-4fa6-b8f8-06e9e45e01a9, max-turns 200, artifacts verdict.json — 2027-01-01T13:57:25Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2027-01-01T14:15:35Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2027-01-01T14:46:24Z
- Implement oracle: implement-fix-4 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2027-01-01T15:04:04Z

## Goal (implementer restatement)

Stop a live mail sender from reaching recipients outside an allowlist, and make our own store the pre-send authority for hard bounces, complaints, and opt-outs. The development sender and the unconfigured sender stay as they are. The binding resolution is Decision 3 and Decision 4 of task 726. Locate `rfc/rfc.md` with `find kanban -type f -path '*/726-rfc-production-email/rfc/rfc.md'` (exactly one match).
- Fence only a sender that can leave the process. `Mail:Sender` `Development` and the unconfigured sender are unchanged, including the empty-pickup log-only completion
- `Mail:Delivery` `Unrestricted` is the only opt-out. A missing value, `Development`, and `Staging` are fenced. Do not read `ASPNETCORE_ENVIRONMENT` for this
- Allowlisted recipients (parsed DNS labels, case-insensitive, never a substring; one addr-spec) go to the live sender. Everyone else is written to `Mail:FenceDirectory` with the original `To`, result `Fenced`, no throw. An allowlist match does not waive the unsubscribe refusal
- `FenceDirectory` is not `PickupDirectory`. Startup fails when a live sender is fenced and the directory is empty. The admin copy states that the directory is an inspection sink, not an MTA pickup
- Feedback's verified-address or rate-limit gate still applies to an allowlisted live send. A sink does not trip it
- EF implementations of the suppression and opt-out stores replace the in-memory ones only when `PostgresDbModule` has a connection string, after that module runs. The durability flag is what startup reads
- `Delivery=Unrestricted` throws at startup unless the durable store is registered. The check is not inside `MailModule`, which runs before `PostgresDbModule`. `SmokeNoPostgres` does not set `Unrestricted` and still builds
- Hard bounce and complaint suppress every category. Opt-out suppresses `Announcement` and `Lifecycle` only. Soft bounces are not stored as suppressions. Normalize the address before lookup
- RFC 8058 one-click for `Announcement` and `Lifecycle` only: HTTPS URI in angle brackets, no redirect, form body `List-Unsubscribe=One-Click`, `200` or `202` with an empty body, GET does not opt out, a repeat POST succeeds. Transactional carries neither unsubscribe header
- Emit RFC 8058 headers for `Announcement` and `Lifecycle` only when the application endpoint works: `PublicBaseUrl` is HTTPS and the data-protection ring is the durable postgres ring. Those messages also include a visible unsubscribe in the body. Transactional carries neither header
- Call `NonTransactionalSendGuard.RequireUnsubscribePath` before a live sender writes to the network. Refuse `Announcement` and `Lifecycle` when neither the application endpoint nor verified provider-managed unsubscribe handling is available. Dropping the headers and sending is a failure. Do not add an allowlist argument. `Transactional` still sends
- Keep `non-transactional-send-guard-tests.cs`. It refuses `Announcement` and `Lifecycle` when the durable key ring is missing and when `PublicBaseUrl` is not HTTPS, with no verified provider path, and it lets `Transactional` through. Add a test that the live sender is not called in each of those two states
- `/Admin/Mail` shows sender id, whether From is set, delivery mode, allowlist sizes, whether suppression storage is durable, and the last test-send. Test-send uses the same pipeline. Permission is the existing administrator permission. The page is host UI, not a type in `TimeWarp.Mail`
When a provider manages `List-Unsubscribe` itself, our store learns from that provider's subscription webhook. Our token URL is the POST target only when we supply the headers. Adapter webhook verifiers are task 726-003. This task owns the store methods they call.

Fix pass 4 (M11) applies the existing administrator permission to both browser sessions and linked agents with an admin.access grant.

## Implementation notes

Fix pass 2 addresses M1–M9 from round 1, including the emitted form, browser result, durable stores, generated admin operations, component analyzer, inspection files and page evidence.

- Live adapters register a keyed `ILiveEmailTransport` under the configured sender id. The host wraps it in the scoped pipeline. Task 726-003 owns provider integration and webhook verification.
- The feedback quota is one live attempt per recipient per minute per process. Fenced and suppressed messages consume no quota. Admin test status is process-local and contains only a timestamp and outcome.
- The PostgreSQL registration marks the durable ring beside PersistKeysToDbContext. The migration uses a composite key so opt-out and suppression can coexist. Repeated writes use ON CONFLICT DO NOTHING.
- A direct POST during browser validation exposed a route collision with the Blazor confirmation page. The one-click POST now takes priority over the page route.

### Round 1 fixes

- M1–M4. Send the RFC 8058 key/value header, accept both form encodings and list the anonymous POST in OpenAPI exclusions. Only the browser confirmation redirects to a result page.
- M5. Exercise the migrated PostgreSQL schema and both registration paths. The template already excludes the entire infrastructure test project without PostgreSQL. Added the individual registration test exclusion.
- M6–M7. Replace /mail/status with generated AdminAccess operations and state actions, register the Mail tag and snapshot types, and show the last outcome and UTC time separately. TWA0026 now checks Razor declaration files containing user-authored component methods.
- M8–M9. Share a MIME writer between development pickup and fenced inspection and document keyed senders and the default fence.

### CI fix pass 3

Run 53151034045 exposed a PostgreSQL-only namespace import after the admin handlers were added. Web application now imports TimeWarp.Mail for both variants. The SPA catalog checks the two human-visible administrator actions. This pass incorrectly exempted the mail endpoints from delegation checks. Fix pass 4 removes that exemption.

## Results

Live mail now checks the recipient allowlist and local suppression records before delivery. Announcement and lifecycle messages require a working unsubscribe path. PostgreSQL hosts store suppressions and opt-outs durably, and unrestricted delivery requires both stores. Administrators can inspect the settings and send a test through the same pipeline. Linked agents granted `admin.access` can use both mail endpoints. See the [mail page](evidence/admin-mail.png), [unsubscribe confirmation](evidence/mail-unsubscribe.png) and [success message](evidence/mail-unsubscribe-success.png).

### How to validate

- Smoke with `Postgres__UseDataVolume=false ./bin/dev run`. Expect the first passkey administrator to see durable storage on /Admin/Mail. Send a Development test with empty pickup and expect Accepted. Open a protected /Mail/Unsubscribe link anonymously and confirm. Expect a visible success message and a visible error for a damaged link. Verified all three results with Playwright CLI using the ephemeral host ring and a test address. No live transport was used.
- `./bin/dev build` passed with zero warnings and zero errors. After the targeted tests exposed a missing OpenAPI tag description and automatic redirect following, the two affected files were rebuilt and rerun together.
- `./bin/dev test <files>` ran the seven files below together. Only the sender guard is a standalone runfile. The CLI selected project classes for the other six.
- `source/container-apps/web/platform/mail/non-transactional-send-guard-tests.cs` passed, including the exact header and rich fence file.
- `tests/container-apps/web/web-server-integration-tests/features/mail/one-click-tests.cs` passed on rerun, including the emitted header body, multipart repeats and both browser results.
- `tests/container-apps/web/web-server-integration-tests/features/mail/mail-registration-tests.cs` passed with and without a connection.
- `tests/container-apps/web/web-infrastructure-tests/ef-mail-preferences-tests.cs` passed against migrated PostgreSQL.
- `tests/analyzers/timewarp-architecture-analyzers-tests/component-side-effect-category-analyzer-tests.cs` passed including GetFromJsonAsync in a Razor declaration.
- `tests/container-apps/web/web-server-integration-tests/open-api-served-route-coverage-tests.cs` passed on rerun with the generated operations and anonymous exclusion.
- `tests/container-apps/web/web-spa-integration-tests/features/application/page-registry-tests.cs` passed.
- Earlier implementation gates passed for `./bin/dev db add-migration MailPreferences`, `./bin/dev check-version`, SmokeDefault under `./bin/dev template-smoke` and `./bin/dev template-smoke --variant SmokeNoPostgres` after the data protection import fix.
- `ganda repo audit --fix` passed with 48 checks passed, 0 failed and 6 warnings, including an unresolved latest TimeWarp.Mail release.

#### CI fix pass 3

- `./bin/dev build` passed with zero warnings and errors on the final code.
- Ran `./bin/dev test source/container-apps/web/features/agent-links/agent-link-delegation-tests.cs tests/container-apps/web/web-spa-integration-tests/features/application/action-catalog-tests.cs` in one invocation.
- `source/container-apps/web/features/agent-links/agent-link-delegation-tests.cs` passed all 12 runfile tests, including the browser-session and policy assertions.
- `tests/container-apps/web/web-spa-integration-tests/features/application/action-catalog-tests.cs` passed all 10 tests via the project class filter. This file has no standalone runfile guard.
- Smoke with `./bin/dev template-smoke --variant SmokeNoPostgres`. Expect both admin handlers to compile without PostgreSQL. Passed, including the generated CLI build and Jaribu tests.
- `ganda repo audit --fix` passed with 49 checks passed, 0 failed and 5 warnings covering build settings, gitignore scope, TimeWarp.Mail release lookup, workflow settings and written paths.

#### Fix pass 4 (M11)

Both mail contracts now accept `SessionOrAgentToken` and still require `admin.access`. The OpenAPI tag describes both callers. Only the directory sync contracts keep their explicit browser exceptions. SPA catalog visibility is unchanged.

- `./bin/dev build` passed with 0 errors and 0 warnings.
- `./bin/dev test source/container-apps/web/features/agent-links/agent-link-delegation-tests.cs` passed all 12 tests. Expect every delegable mail contract to accept the agent scheme and `admin.access` to be reachable.
- Smoke with `./bin/dev template-smoke --variant SmokeDefault`. Expect the generated app to build and its delegation checks to pass. Passed, including all three Jaribu test projects.
- `ganda repo audit --fix` passed with 49 checks passed, 0 failures and 5 warnings about build settings, gitignore scope, TimeWarp.Mail release lookup, workflow settings and written paths.

### Review disposition

Two rounds, effort 3, general reviewer. Round 2 confirmed M1–M9 fixed and raised one nit, M10, marked wontfix. Final counts are 0 open, 9 fixed (6 bugs, 2 suggestions, 1 nit) and 1 wontfix nit. Outcome is accepted-exceptions. See [disposition](review/disposition.md) and [framework](review/review-framework.md). The host writes the round 2 findings under `review/round-2/`.

Round 3 reviewed the CI fix pass, a682e6227..de5fa9d4e, and raised one bug, M11, which is open. The mail contracts refuse linked agents and the delegation test was given an exemption, with no recorded reason. The round 2 disposition no longer stands until M11 is settled. Current counts are 1 open bug, 9 fixed and 1 wontfix nit. The host writes the round 3 findings under `review/round-3/`.

Round 4 (effort 2, general reviewer) reviewed the M11 fix, de5fa9d4e..e8cdc64e8, and confirmed it. It raised one nit, M12, marked wontfix. Final counts after four rounds are 0 open, 10 fixed (7 bugs, 2 suggestions, 1 nit) and 2 wontfix nits (M10, M12). Outcome is accepted-exceptions, with the rationale in [disposition](review/disposition.md). The host writes the round 4 findings under `review/round-4/`.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6, M7, M8, M9
- Round 2: Done
- Round 3: Blocked — open M11
- Round 4: Done
