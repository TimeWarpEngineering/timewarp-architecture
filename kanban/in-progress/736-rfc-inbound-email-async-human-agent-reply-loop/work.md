## Goal (implementer restatement)

Design a provider-agnostic inbound email ingestion and asynchronous human-agent reply loop, and fold the accepted decisions into this task.

- Production applications need asynchronous human review by replying to outbound mail, with cryptographic sender checks and prompt-injection quarantine.
- Today there is no inbound ingestion, reply routing, or email-to-workflow bridge. Outbound mail lives in `source/container-apps/web/platform/mail/`. RFC 726 scopes the outbound message and RFC 5322 threading headers.
- Identity, agent links, and feedback authenticate browser sessions and DPoP agent tokens. They do not verify an inbound email sender.
- The design covers a normalized inbound envelope with no Microsoft 365 or Entra dependency in the core, signed subaddress correlation back to a workflow, cryptographic sender binding, quarantine of untrusted email content, durable idempotent ingestion, and a-la-carte packaging with no new `.template.config/template.json` boolean flag.
- Decision 1 compares webhook delivery with an optional mailbox-scan adapter, using CrunchIt's month-end scan as the example. The mock only records the last scan.
- Decision 2 designs the tamper-evident reply token across `Reply-To`, `Message-Id`, `In-Reply-To`, and `References`.
- Decision 3 sets the trust threshold before an inbound reply is attributed to a `PrincipalId`.
- Decision 4 separates deterministic signed actions from free-text steering and blocks state changes outside pre-authorized bounds.
- Decision 5 defines the scan cursor, webhook deduplication, attachment durability, postgres and `SmokeNoPostgres` persistence, and the retry boundary.
- Decision 6 packages normalization, token cryptography, quarantine, and provider adapters as removable libraries registered with `IModule`.
- Objective invariants stay outside the vote: never trust a raw `From:` header, treat every inbound body and attachment as untrusted, no Microsoft 365 or Entra in the core, no new template boolean flag, and `SmokeNoPostgres` build parity.
- A subject tag alone never authorizes a stage change. Tag parsing, client and month matching, and stage changes stay in CrunchIt.
- Fold accepted decisions into Design regions or foundational contracts on this task, and reserve child kitchens with `Lands-with: 736` where implementation spans slices.

## Session

- Round 2 general reviewer, Codex session `01a2d15f-89f9-71c3-92cb-963657eac27a`, effort 2, budget 120 turns, harness uncapped. Read-only reference check by `lookup` (GPT-6-luna).

- Implementer: Grok session on task 736 (2027-01-01)
- Reviewer: grok-architecture, session `01a2d120-0731-78d2-93b6-7d1f057291c6` (2027-01-01)
- Reviewer: grok-security, session `01a2d120-0731-78d2-93b6-7d2c612d87f1` (2027-01-01)
- Reviewer: grok-adversarial, session `01a2d120-0738-7ec3-a30f-a4a7f4e78db2` (2027-01-01)
- Reviewer: claude-sonnet-5-6 (Anthropic first-party). Session `21f95be1-df62-464b-801e-651814904ae6`. Invoked `claude -p --model sonnet --output-format json` on 2027-01-01. The JSON `modelUsage` key is `claude-sonnet-5-6`. Ballot: `rfc/claude-ballot.md`. This session is not one of the three Grok sessions.
- Round 1 general reviewer, Codex session `01a2d135-b8c6-7970-889b-d195799b3a93`, effort 3, turn cap 200. Read-only lifecycle check by `check` (GPT-6.2-sol).
- Review oracle: review by reviewer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 200), artifacts verdict.json — 2027-01-01T12:26:11Z
- Fix pass implement-fix-2 (2027-01-01): folded the Claude ballot, required both verdicts and a principal-bound credential, and split delivery evidence from the effect.
- Implement oracle: implement-fix-2 by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a2d137-35ca-7c30-ad86-6695f286155c, max-turns 500, Done — 2027-01-01T13:09:08Z

## Results

Attribution of an inbound message now requires a transport check, aligned DKIM pass, and a DMARC pass, and the verified address must name the same principal as the token. A fourth ballot, Claude Sonnet session `21f95be1-df62-464b-801e-651814904ae6`, is recorded beside the three Grok ballots. `VerifiedPrincipalEmail` is issued only by internal `VerificationBoundary.Issue`, which carries the principal id; `Profile.SetEmail` must not call it, and a separate assembly cannot. `InboundReplyTrust.Reconcile` returns one disposition independent of arrival order, so a tokenless webhook cannot hide a verified mailbox proposal and a mailbox copy cannot hide a webhook named action. The webhook commits a retrieval job before acknowledging, and replay covers a crash after acknowledgment and after consumption. The evidence matrix names `Principal` and the feedback blob store. Children 736-001 through 736-004 follow that resolution. The production verification store stays in 736-003.

### Round 2 review disposition

Changes requested after two general rounds. Six bugs fixed (M1–M3, M5–M7), three open (M4, M8, M9), no exceptions, suggestions or nits. The prior goal misread is recorded in Learnings. Round 2 checked the fix delta and recorded gates without rerunning them.

- M4 remains open. Exercise consumption between arrivals, including a mailbox confirmation before the actionable webhook.
- M8 requires a consistent assembly for the internal issuer and its production caller after the move in 736-001.
- M9 requires checking the original recipient address on an ordinary token reply even when the same principal verifies a different address.

Host records are `review/review-framework.md`, `review/round-2/merged.md` and `review/round-2/verdict.json`.

### How to validate

**Smoke**

```bash
./bin/dev build
./bin/dev test source/container-apps/web/platform/mail/inbound-reply-trust-tests.cs
./bin/dev template-smoke
ganda repo audit --fix
```

**Expect**

- `./bin/dev build`: PASS, 0 errors, 0 warnings, 72.5s. Full log `artifacts/dev-logs/build.log`.
- `./bin/dev test source/container-apps/web/platform/mail/inbound-reply-trust-tests.cs`: passed in 24.8s. The file is a standalone runfile (`#if !JARIBU_MULTI`). It is also compiled into `web-jaribu-tests`; CI runs that aggregator. The runfile covers missing, unavailable, gray, and failed DMARC apart from DKIM, a mismatched principal with the same address, both arrival orders with and without a token, and issuance only through `VerificationBoundary.Issue`.
- `./bin/dev template-smoke`: SUCCEEDED. Variants were SmokeDefault and SmokeNoPostgres (no `--matrix`). SmokeDefault OK: build 0 warnings, 0 errors; generated `dev build` passed; standalone runfiles create-role 6/6, weather forecasts 5/5, hello 4/4. SmokeNoPostgres OK: build 0 warnings, 0 errors.
- `ganda repo audit --fix`: exit 0. 49 passed, 0 failed, 5 warnings (`build-settings`, `gitignore-scope`, `task-live-dead-end`, `workflow-settings`, `written-paths`). `kanban-landed` was Info. `--fix` changed no file on this pass.

No page, `.razor`, `.css`, or script changed, so there is no screenshot.

### Evidence boundaries

- **Proved:** the trust runfile and the generated-app smoke above.
- **Trusted assumptions:** RFC 5321 §4.5.3.1.1 local-part limit; provider pages cited in `rfc/rfc.md`.
- **Out of scope:** a live Resend or SES webhook, a CrunchIt stage write, and the production verification store.

## Checklist additions

- `736-001`: an unauthenticated delivery is not evidence and cannot claim the effect key; differing bodies under one `Message-Id` do not create a second effect; the development intake does not parse `Authentication-Results` or invent a `Pass`.
- `736-002`: the purpose field is the action binding. Arguments are not stored on the row.
- `736-003`: the only production caller is internal `VerificationBoundary.Issue`. Do not make `Issue` public.
- `736-004`: commit a `RetrievePending` job before `200`, and attribute only when both aligned DKIM and DMARC are `pass`.

## Refactor proposal

None. Same-assembly feature code can still call internal `Issue`. `Profile.SetEmail` is forbidden from doing that by its Design region and by child 736-003. This task does not add an analyzer.

## Spec corrections

The goal is unchanged. The resolution text that contradicted invariant 1 is corrected.

- Original Decision 3 resolution: aligned DKIM with no DMARC record is acceptable, and grok-adversarial's "aligned DKIM or a real DMARC pass" was the recorded dissent. Change: that sentence is withdrawn. Attribution requires transport authentication, aligned DKIM pass, and DMARC pass. SPF-only DMARC is not enough. Gray, missing, and unavailable are not pass.
- Original Decision 5: one disposition per message, so the first delivery wins. Change: evidence rows stay separate from one effect. `Reconcile` is order-independent. A bad signature is not evidence and cannot claim the `Message-Id`. Retrieval is committed before acknowledgment, and a crash after `200` retries without another webhook.
- Original Design claim: a generated app cannot mint `VerifiedPrincipalEmail` because `Issue` is internal. Change: a separate assembly cannot call `Issue`. Feature code compiled into the web application assembly can. `Profile.SetEmail` must not call it.

## Learnings

The first restatement treated "do not trust raw From" as the whole sender rule and recorded three Grok ballots as the reviewer set. Invariant 1 requires a DMARC pass as well as aligned DKIM, and the task requires ballots from different models. This pass records claude-sonnet-5-6 session `21f95be1-df62-464b-801e-651814904ae6` and makes `Decide` take both verdicts. The earlier resolution that allowed a missing DMARC record is withdrawn.

## Review

- Round 1: ChangesRequested — M1 through M7. This fix pass addresses them. The host runs review round 2.
- Round 2: Blocked — open M4, M8, M9
