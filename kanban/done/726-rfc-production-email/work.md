# Work — 726 RFC: Production email

## Goal (implementer restatement)

- Author `rfc/rfc.md` under this task folder following `tw-rfc-ballot`.
- Inventory current `platform/mail`, library packaging (`source/libraries/`), localization (`665`), and Feedback email call sites in an evidence matrix with verified repository paths.
- Separate objective invariants (CRLF header-injection defense across address, subject, RFC 5322 threading, and custom headers; zero core-mail dependency on Microsoft 365 / Entra; avoiding new `.template.config/template.json` feature flags; `SmokeNoPostgres` build compatibility) from Decisions 1–6.
- Present first-principles options, trade-offs, and an author lean for each decision, evaluating email providers openly on engineering merit without pre-excluding candidates.
- Collect independent multi-reviewer ballots (including an adversarial reviewer) under `## Reviewer opinions`, re-verify falsifiable claims against the codebase, and complete the tally table.
- Fold accepted decisions into authoritative artifacts on this host task (Design regions, skill/ADR guidance, or foundational contracts as appropriate, plus child implementation tasks created via `ganda kanban reserve --parent 726 --title "..."` with `Lands-with: 726` for multi-slice implementation — never a separate "Apply RFC resolutions" task).
- Record ballot outcomes, child task breakdown / deferrals, and validation steps in `work.md` (`## Results`).

## Session

- Review round 2 (2026-12-31), Codex general reviewer, effort 2, uncapped harness. A read-only helper checked the RFC and child task changes.
- RFC oracle: Grok 4.7 (2026-12-31)
- Review round 1 (2026-12-31), Codex general reviewer, effort 2, uncapped harness. A read-only helper traced the feedback callers.
- Review oracle: review by reviewer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 120), artifacts verdict.json — 2026-12-31T06:28:53Z
- Fix pass implement-fix-2 (2026-12-31): M1 bare addr-spec, M2 unsubscribe refusal, M3 template smoke, M4 task-id lookup, M5 pin stamp wording.
- Implement oracle: implement-fix-2 by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a2cac9-b745-7373-bfc2-4f6fdabaf731, max-turns 500, Done — 2026-12-31T06:59:43Z

## Results

Production mail stays vendor-neutral. Core options do not name a provider, and core mail does not reference Microsoft 365 or Entra. The first adapters, in child tasks, are SMTP and Resend. A live sender is allowlisted or sunk; the development pickup is not fenced, because it opens no socket. Suppression lives in our store, durable only with postgres, and unrestricted delivery refuses to start without that store. Single sends stay on the request, with retry only behind Resend's idempotency key. The core moves to a packable `TimeWarp.Mail` library in the same shape as identity, without a new template symbol. `To` is one bare addr-spec: one `@`, a dot-atom on each side, and no Unicode whitespace. `Announcement` and `Lifecycle` refuse before transport unless an HTTPS durable-ring endpoint or verified provider-managed one-click handling is available. An allowlist does not waive that refusal.

Ballots: grok-architecture, grok-deliverability, and grok-adversarial (2026-12-31). Decisions 2, 4, and 5 were unanimous with corrections. Decision 1 keeps Resend first: Postmark's support article says it has no idempotency key. Decision 3 takes the adversarial third option for the development sender and keeps allowlist-or-sink for live senders, with a separate fence directory and a required read of `EmailSendResult`. Decision 6 keeps the library extraction; the adversarial "leave it in `platform/mail`" dissent is recorded and not adopted, because an adapter cannot reference the web application. Resolution text is in `rfc/rfc.md`.

Fold-in on this task: Design regions on the mail types, the bare addr-spec guard, `MailCategory`, `NonTransactionalSendGuard`, and three `Lands-with: 726` children. No product adapter, fence, or postgres mapping landed here. The guard is the refusal the fence child calls before a live write.

Children:

- `726-001` extracts `TimeWarp.Mail`, adds `PackageVersion Include="TimeWarp.Mail" Version="$(TimeWarpPlatformVersion)"`, and upgrades the message, the send result, and the feedback call sites.
- `726-002` fences live senders, calls the guard before transport, and adds bounce, complaint, opt-out, and RFC 8058 storage. Depends on 726-001.
- `726-003` adds the Resend and SMTP packages, unreferenced by the template host. Depends on 726-002.

Deferrals, not filed as children: Postmark, Amazon SES, Mailgun, Azure Communication Services, and Graph `sendMail`; SMTP bounce intake (unrestricted SMTP stays refused until that exists); `IEmailOutbox` and announcement or lifecycle waves until task 728 has a worker. Task 665's catalog is not required for the template function. Task 273's verified-address or rate-limit gate still applies before feedback uses a live sender.

### How to validate

**Smoke**

```bash
git diff origin/master...HEAD --stat
find kanban -type f -path '*/726-rfc-production-email/rfc/rfc.md' -print
find kanban -type f -path '*/726-00*/task.md' -print
```

Expect: exactly one RFC. This walk printed `kanban/in-progress/726-rfc-production-email/rfc/rfc.md` and no other match. Each of `726-001`, `726-002`, and `726-003` contains `Lands-with: 726`. The Host field and those three child descriptions use the same `find` path, not `kanban/to-do/`.

**Automated**

```bash
./bin/dev build
./bin/dev test source/container-apps/web/features/feedback/feedback-filing-tests.cs source/container-apps/web/platform/mail/non-transactional-send-guard-tests.cs tests/container-apps/web/web-server-integration-tests/features/mail/development-email-sender-redaction-tests.cs
ganda repo audit --fix
./bin/dev template-smoke
```

This walk, on the commit tree: `./bin/dev build` passed with 0 warnings and 0 errors in 64.7s. `feedback-filing-tests.cs` passed in 32.9s (standalone runfile, `#if !JARIBU_MULTI`). `non-transactional-send-guard-tests.cs` passed in 7.3s after the final assertion edit (standalone runfile, `#if !JARIBU_MULTI`). `development-email-sender-redaction-tests.cs` is not a standalone runfile; `./bin/dev test` ran `DevelopmentEmailSender_.SendAsync_Should` in 10.1s and passed. CI runs that project file. `ganda repo audit --fix` failed once on six `NoWarn` ids in the new guard test; that line was removed and the audit was run again: 50 passed, 0 failed, 4 existing warnings. `./bin/dev template-smoke` succeeded. SmokeDefault built with 0 warnings and its generated aggregators passed (web-jaribu 718/718, api-jaribu 14/14, timewarp-testing-tests 19/19). SmokeNoPostgres built with 0 warnings and 0 errors.

**Not in scope:** a live Resend or SMTP send, the fence directory, and the unsubscribe endpoint. Those are the child tasks. `726-002` still adds the test that the live sender is not called when either unsubscribe prerequisite is missing.

### Review disposition

Round 2 closed the review at `cd06bf62ba77bd5aebcfb24e6797a87f90da854c`. Disposition is **clean** after two rounds with the general reviewer at effort 2. All three bugs (M1–M3) and both suggestions (M4–M5) are fixed. No nits, open findings or exceptions remain. The fix diff and recorded validation cover both guards and both smoke configurations. The RFC lookup returned one file. Live transport integration stays with 726-002. See `review/review-framework.md`, `review/round-2/merged.md` and `review/round-2/verdict.json`.

Round 1 reviewed `c7533136b930737953b96fe1e2f448b9abf7755c` and requested a fix pass. This pass addresses M1 (bare addr-spec, including `a@b@example.com` and non-ASCII whitespace), M2 (refusal before transport, both missing prerequisites tested), M3 (template smoke recorded), M4 (task-id lookup, one RFC), and M5 (stamp replaces every `$(TimeWarpPlatformVersion)` pin; the fragment list is the smoke check). See `review/round-1/merged.md`.

## Checklist additions

- Deferred: Postmark, SES, Mailgun, Azure Communication Services, and Graph adapters.
- Deferred: SMTP bounce intake, so unrestricted SMTP stays refused.
- Deferred: `IEmailOutbox` and scheduled waves until task 728 has a worker.

## Spec corrections

- Original (Decision 4): "Those headers are not emitted when the ring will not survive a restart, because the token would not verify in the next process." Change: `Announcement` and `Lifecycle` refuse before transport when neither a working application endpoint (HTTPS `PublicBaseUrl` and the durable postgres ring) nor verified provider-managed unsubscribe handling is available. Omitting the headers is not a send. An allowlist does not waive it.
- Original (Decision 6): "`TimeWarpStampPlatformPins` only rewrites pins on that list." Change: the stamp target replaces every `Version="$(TimeWarpPlatformVersion)"` in the props text. `PlatformPinIncludeFragments` and `PlatformPinCount` are the smoke validation. Child `726-001` adds `PackageVersion Include="TimeWarp.Mail" Version="$(TimeWarpPlatformVersion)"` in the same change as the matcher and the count.
- Original (work.md smoke and the three child descriptions): `kanban/to-do/726-rfc-production-email/rfc/rfc.md`. Change: `find kanban -type f -path '*/726-rfc-production-email/rfc/rfc.md'`, which must print exactly one file.

## Refactor proposal

None.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5
- Fix pass: M1–M5 addressed on this id
- Round 2: Done
