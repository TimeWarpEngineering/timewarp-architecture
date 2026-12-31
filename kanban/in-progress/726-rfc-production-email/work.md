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

- RFC oracle: Grok 4.7 (2026-12-31)
- Review round 1 (2026-12-31), Codex general reviewer, effort 2, uncapped harness. A read-only helper traced the feedback callers.
- Review oracle: review by reviewer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 120), artifacts verdict.json — 2026-12-31T06:28:53Z

## Results

Production mail stays vendor-neutral. Core options do not name a provider, and core mail does not reference Microsoft 365 or Entra. The first adapters, in child tasks, are SMTP and Resend. A live sender is allowlisted or sunk; the development pickup is not fenced, because it opens no socket. Suppression lives in our store, durable only with postgres, and unrestricted delivery refuses to start without that store. Single sends stay on the request, with retry only behind Resend's idempotency key. The core moves to a packable `TimeWarp.Mail` library in the same shape as identity, without a new template symbol. `To` now rejects a second recipient (comma, semicolon, or whitespace) so that hole cannot wait for the library move.

Ballots: grok-architecture, grok-deliverability, and grok-adversarial (2026-12-31). Decisions 2, 4, and 5 were unanimous with corrections. Decision 1 keeps Resend first: Postmark's support article says it has no idempotency key. Decision 3 takes the adversarial third option for the development sender and keeps allowlist-or-sink for live senders, with a separate fence directory and a required read of `EmailSendResult`. Decision 6 keeps the library extraction; the adversarial "leave it in `platform/mail`" dissent is recorded and not adopted, because an adapter cannot reference the web application. Resolution text is in `rfc/rfc.md`.

Fold-in on this task: Design regions on the mail types, the one-addr-spec guard, and three `Lands-with: 726` children. No product adapter, fence, or postgres mapping landed here.

Children:

- `726-001` extracts `TimeWarp.Mail` and upgrades the message, the send result, and the feedback call sites.
- `726-002` fences live senders and adds bounce, complaint, opt-out, and RFC 8058 storage. Depends on 726-001.
- `726-003` adds the Resend and SMTP packages, unreferenced by the template host. Depends on 726-002.

Deferrals, not filed as children: Postmark, Amazon SES, Mailgun, Azure Communication Services, and Graph `sendMail`; SMTP bounce intake (unrestricted SMTP stays refused until that exists); `IEmailOutbox` and announcement or lifecycle waves until task 728 has a worker. Task 665's catalog is not required for the template function. Task 273's verified-address or rate-limit gate still applies before feedback uses a live sender.

### How to validate

**Smoke**

```bash
git diff origin/master...HEAD --stat
test -f kanban/to-do/726-rfc-production-email/rfc/rfc.md
grep -n 'Lands-with: 726' kanban/to-do/726-00*/task.md
```

Expect: the RFC, three child kitchens, and the mail Design and `EmailMessage` edits. Each child file contains `Lands-with: 726`.

**Automated**

```bash
./bin/dev build
./bin/dev test source/container-apps/web/features/feedback/feedback-filing-tests.cs tests/container-apps/web/web-server-integration-tests/features/mail/development-email-sender-redaction-tests.cs
ganda repo audit --fix
```

This walk: `./bin/dev build` passed with 0 warnings and 0 errors. The two test files passed (filing runfile 47.5s, `DevelopmentEmailSender_.SendAsync_Should` 10.9s). `ganda repo audit --fix` exited 0 with 50 passed, 0 failed, and 4 existing warnings.

**Not in scope:** a live Resend or SMTP send, the fence directory, and the unsubscribe endpoint. Those are the child tasks.

### Review disposition

Round 1 reviewed `c7533136b930737953b96fe1e2f448b9abf7755c` against the task and matching restatement. The general reviewer requested a fix pass. Three bugs and two suggestions remain open, with no nits, fixes, or exceptions. M1 covers recipient validation, M2 covers required unsubscribe headers, and M3 covers missing template smoke evidence. M4 and M5 cover the RFC paths and package stamping guidance. The reviewer inspected the recorded gates without rerunning them. See `review/review-framework.md` and the host-generated `review/round-1/merged.md` and `review/round-1/verdict.json`.

## Checklist additions

- Deferred: Postmark, SES, Mailgun, Azure Communication Services, and Graph adapters.
- Deferred: SMTP bounce intake, so unrestricted SMTP stays refused.
- Deferred: `IEmailOutbox` and scheduled waves until task 728 has a worker.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5
