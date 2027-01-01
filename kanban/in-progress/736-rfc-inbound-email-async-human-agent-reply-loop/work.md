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

- Implementer: Grok session on task 736 (2027-01-01)
- Reviewer: grok-architecture, session `01a2d120-0731-78d2-93b6-7d1f057291c6` (2027-01-01)
- Reviewer: grok-security, session `01a2d120-0731-78d2-93b6-7d2c612d87f1` (2027-01-01)
- Reviewer: grok-adversarial, session `01a2d120-0738-7ec3-a30f-a4a7f4e78db2` (2027-01-01)

- Round 1 general reviewer, Codex session `01a2d135-b8c6-7970-889b-d195799b3a93`, effort 3, turn cap 200. Read-only lifecycle check by `check` (GPT-6.2-sol).
- Review oracle: review by reviewer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 200), artifacts verdict.json — 2027-01-01T12:26:11Z

## Results

Inbound mail is a separate trust decision from outbound send. Three Grok reviewers balloted `rfc/rfc.md`. The resolution is folded into `InboundReplyTrust` and `VerifiedPrincipalEmail`, short Design notes on the outbound mail types and on `Profile.SetEmail`, and four child kitchens that land with this branch.

The reply token cannot be an HMAC payload. RFC 5321 limits the local-part to 64 octets, and the payload the first draft put there does not fit. The address will carry `reply+` plus a 128-bit id. The row holds purpose, recipient binding, and expiry. Aligned DKIM is required before any text or named action. A subject tag never writes a stage, including after the sender is verified. `Profile.Email` is not a verified address. `VerifiedPrincipalEmail.Issue` requires a ceremony, and production has no caller until child 736-003.

Children, all `Lands-with: 736`: `736-001` inbox, cursor, and development `.eml` intake; `736-002` the opaque reply id; `736-003` the verification store; `736-004` the Resend inbound adapter. CrunchIt keeps tag parsing and does not gain an unattended stage write. Postmark, SES, Mailgun, Cloudflare, and Azure Communication Services stay unbuilt. Tasks 728 and 731 still own the job runner and the shared blob port.

`ganda repo audit --fix` bumped `<Version>` in `source/Directory.Build.props` from `2.0.0-beta.55` to `2.0.0-beta.56`.

### How to validate

**Automated**

```bash
./bin/dev build
./bin/dev test source/container-apps/web/platform/mail/inbound-reply-trust-tests.cs --no-build
ganda repo audit --fix
```

**Expect**

- `dev build`: 0 errors, 0 warnings.
- The trust runfile passes. Unauthenticated transport, a missing DKIM verdict, a webhook with no token, a mailbox DKIM failure, and an invalid token do not return `NamedAction`. A verified mailbox scan with no token returns `UntrustedText`. A named action runs only for a webhook with an authentic, bound, verified token. The same facts on a mailbox scan return `BrowserConfirmation`. Rights and agent-link purposes never return `NamedAction`.
- `ganda repo audit --fix`: 0 failed. This run reported 50 passed, 0 failed, and 4 existing warnings (`build-settings`, `gitignore-scope`, `workflow-settings`, `written-paths`).

**Not in scope:** a live Resend or SES webhook, a CrunchIt stage write, and a production verification ceremony. Those are the child kitchens and the CrunchIt deferral.

### Evidence boundaries

- **Proved:** none.
- **Trusted assumptions:** RFC 5321 §4.5.3.1.1 local-part limit; provider pages cited in `rfc/rfc.md` for Svix, Resend `authentication`, SES verdicts, Mailgun's HMAC coverage, Postmark's lack of HMAC, and Cloudflare's `Authentication-Results` rule.
- **Empirical checks:** `./bin/dev build` passed (0 errors, 0 warnings). `./bin/dev test source/container-apps/web/platform/mail/inbound-reply-trust-tests.cs --no-build` passed in 11.7s. `ganda repo audit --fix` exited 0 (50 passed, 0 failed, 4 warnings). The post-commit attest then failed `runfile-executable` because the new runfile was not executable. It now matches the other mail runfiles.
- **Out of scope:** live provider delivery, CrunchIt stage changes, and the verification store.

### Review disposition

Round 1, general, effort 3. Fix pass required. Seven open bugs (M1–M7), zero fixed or waived. The host records the review under `review/review-framework.md`, `review/round-1/merged.md` and `review/round-1/verdict.json`. Reviewed the recorded build, trust tests and audit without rerunning gates. Generated-app smoke results are missing.

## Learnings

The restatement reduced the sender invariant to rejecting raw From and omitted the requirement for ballots from different models. The original task requires DKIM/DMARC verification and independent models. The resolution allows missing DMARC policy and the three recorded ballots all identify Grok.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6, M7
