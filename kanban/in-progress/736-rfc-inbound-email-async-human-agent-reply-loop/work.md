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

- Round 4 general reviewer, Codex session `01a2d19c-56a8-7903-9a82-e6aa23b9a01a`, effort 2, budget 120 turns, harness uncapped. Read-only RFC check by `check` (GPT-6.2-sol).

- Round 3 general reviewer, Codex session `01a2d184-a3db-70b0-9880-9b03007d3229`, effort 3, budget 200 turns, harness uncapped. Read-only delta check by `check` (GPT-6-luna).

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
- Fix pass implement-fix-3 (2027-01-01): a consumed weaker disposition stays open for a stronger delivery, the issuer and the ceremony share `TimeWarp.Mail.Inbound`, and every authentic token checks the stored recipient.
- Implement oracle: implement-fix-3 by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a2d160-c711-7e30-80ee-e532ba1936cd, max-turns 500, Done — 2027-01-01T13:30:30Z
- Fix pass after verify Fail (2027-01-01): merged `origin/master` `ae2f39963`. Task 726-001 had moved `EmailMessage` into `TimeWarp.Mail` and deleted the old file. The inbound attribution sentence now lives on the extracted type, and the evidence matrix names those paths.
- Fix pass implement-fix-4 (2027-01-01): the stored recipient is `RecipientHash`, and generated-app smoke covers SmokeDefault and SmokeNoPostgres.
- Implement oracle: implement-fix-3 by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a2d171-ff18-7e02-a989-8f449d698144, max-turns 500, Done — 2027-01-01T13:49:14Z
- Conflict: verify found origin/master (ae2f39963) conflicting in source/container-apps/web/platform/mail/email-message-application.cs; implement merges that commit and resolves (try 1 of 2) — 2027-01-01T13:30:38Z
- Implement oracle: implement-fix-4 by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a2d186-1828-7962-adad-7d915d41e3ad, max-turns 500, Done — 2027-01-01T14:14:59Z

## Results

The inbound reply trust fold uses one recipient representation. The token row stores `InboundReplyTrust.RecipientHash`, the lowercase hex SHA-256 of the canonical addr-spec: the local-part stays as written and the domain is lowercased. `Decide` compares those digest bytes with `RecipientHash` of the aligned `From`. A raw address in that column does not bind, and a different verified address of the same principal does not bind. Attribution still requires a transport check, aligned DKIM pass, and a DMARC pass. A consumed `BrowserConfirmation` or `Rejected` stays open, so a later stronger delivery runs once. The issuer and the ceremony share `TimeWarp.Mail.Inbound`. `EmailMessage` lives in `source/libraries/timewarp-mail/email-message.cs`. Generated-app smoke on this tree passed for SmokeDefault and SmokeNoPostgres.

### How to validate

**Smoke**

```bash
./bin/dev build
./bin/dev test --no-build source/container-apps/web/platform/mail/inbound-reply-trust-tests.cs
ganda repo audit --fix
./bin/dev template-smoke
```

**Expect**

- `./bin/dev build`: PASS, 0 errors, 0 warnings, 87.6s. Summary log `artifacts/dev-logs/build-fix4.log`. Full log `artifacts/dev-logs/build.log` records 0 warnings and 0 errors for the solution, `timewarp-testing-tests`, `api-jaribu-tests`, and `web-jaribu-tests`.
- `./bin/dev test --no-build` (one call, `files` is a catch-all): PASS, 1 passed, 0 failed, 6.9s, after one fixture correction. Full log `artifacts/dev-logs/test-fix4.log`.
- `source/container-apps/web/platform/mail/inbound-reply-trust-tests.cs`: passed in 6.9s (`dotnet run --file`). Standalone runfile (`#if !JARIBU_MULTI`). 17 tests, 17 passed, including `StoredRecipientHash_Should_UseThePersistedDigest`.
- `ganda repo audit --fix`: exit 0. 48 passed, 0 failed, 6 warnings (`build-settings`, `gitignore-scope`, `package-pin-currency` for an unpublished `TimeWarp.Mail` release, `workflow-settings`, `written-paths`, and `kanban-landed` at Info for live walks 726-002 and 728). `--fix` changed no file.
- `./bin/dev template-smoke`: exit 0. `Template smoke SUCCEEDED`. Log `artifacts/dev-logs/template-smoke-fix4.log`.
- SmokeDefault: OK. Full smoke. Solution build 0 warnings, 0 errors, 43.21s. Generated `dev build` passed. Standalone runfiles 6/6, 5/5, and 4/4. MTP aggregators 739/739, 14/14, and 19/19.
- SmokeNoPostgres: OK. PR default builds this variant and does not run its test tiers. Solution build 0 warnings, 0 errors, 22.27s. Generation checks, including the tier 1 `JARIBU_MULTI` guard, passed.

No page, `.razor`, `.css`, or script changed, so there is no screenshot.

### Round 4 review disposition

Clean at `9c7890bfc29d0b148a1371b429f95a349fd9feab` after four rounds. General roster, effort 2 this round. All ten bugs fixed, zero open, no suggestions, nits or exceptions.

- M7 closes with the recorded full SmokeDefault pass and SmokeNoPostgres build pass. Both outcomes appear in the template smoke log.
- M10 closes because Decisions 2 and 3, child 736-002 and the trust function now agree on the stored recipient digest. The tests distinguish domain case from local-part case and reject a raw address, a truncated digest and another recipient's digest.
- M1–M6, M8 and M9 remain fixed. The delta matches the task and restatement. Reviewed the recorded build, trust tests, audit and smoke results without rerunning gates.

Host records are `review/review-framework.md`, `review/round-4/merged.md` and `review/round-4/verdict.json`.

### Round 3 review disposition

Changes requested at `6b6f19d503913164f781564917087cd0a4963d41`. Three rounds, general roster, effort 3 this round. Eight bugs fixed, two open, no exceptions, suggestions or nits. M4, M8 and M9 now cover consumption between deliveries, issuer placement and a different verified address on the same principal. M1–M3, M5 and M6 remain fixed.

- M7 reopened. The merge changed the mail assembly used in generated apps. The current validation record omits template smoke for both generated variants.
- M10. Decision 2 and 736-002 store a recipient hash, while Decision 3 and the trust function take the original address. Align the stored representation and the trust input, and exercise the comparison with a value from that representation.

Reviewed the recorded warning-free build, five passing runfiles and audit result without rerunning gates. Host records are `review/review-framework.md`, `review/round-3/merged.md` and `review/round-3/verdict.json`.

### Fix pass after round 3

This pass closes the two bugs round 3 left open.

- M7: `./bin/dev template-smoke` on this tree. SmokeDefault is full smoke and passed, including a warning-free build and the generated test tiers. SmokeNoPostgres is the PR build-only variant and passed with a warning-free build.
- M10: Decision 2, Decision 3, child 736-002, and `TokenIsBound` all use `RecipientHash`. The tests pass that function's return value for a match, and they pass the raw addr-spec for a mismatch. Domain case still matches. Local-part case does not.

### Round 2 review disposition

This fix pass closes the three bugs round 2 left open. Six earlier bugs (M1–M3, M5–M7) stayed fixed. No exceptions, suggestions, or nits were open.

- M4: `Reconcile(executedDisposition, evidence)` sets `Run` only when the new rank is strictly higher. `Finalizes` is true only for `NamedAction` and `UntrustedText`. The trust runfile consumes a mailbox confirmation before the webhook, a named action before the mailbox copy, a tokenless rejection before the mailbox proposal, and a proposal before the tokenless webhook.
- M8: Decision 3, 736-001, and 736-003 name one assembly, `TimeWarp.Mail.Inbound`, for `VerifiedPrincipalEmail` and the ceremony. `Issue` stays internal. The compilation check is a 736-001 checklist item because that child creates the assembly. This task does not add the library.
- M9: `TokenIsBound` requires the stored recipient addr-spec to equal the aligned `From` on every authentic token path. The regression uses the same principal, a newly verified address, and the original token, for `NamedAction` and `ThreadText`.

Host records for the request are `review/review-framework.md`, `review/round-2/merged.md`, and `review/round-2/verdict.json`.

### Merge with origin/master

Verify failed because `origin/master` (`ae2f39963`) deleted `source/container-apps/web/platform/mail/email-message-application.cs` after task 726-001 moved it to `source/libraries/timewarp-mail/email-message.cs`, while this branch had added one Design sentence. The merge keeps the extracted type and puts that sentence on it: inbound attribution is `InboundReplyTrust`, not `EmailMessage`. The same merge kept the outbound-only sentences on `IEmailSender` and `MailModule`. Kitchen add/add conflicts were an older land of this task; the later text already contains that land. Checked claims in `rfc/rfc.md` that named the old paths now name the extracted library. `UseMailPackages` exists. Tasks 728 and 731 are in progress and have an `rfc/`; this tree still has no job runner and no shared blob port.



### Evidence boundaries

- **Proved:** the solution build, the trust runfile (including the persisted hash and a raw-address mismatch), and generated-app smoke for SmokeDefault and SmokeNoPostgres.
- **Trusted assumptions:** RFC 5321 §4.5.3.1.1 local-part limit; provider pages cited in `rfc/rfc.md`.
- **Out of scope:** a live Resend or SES webhook, a CrunchIt stage write, the production verification store, and the inbound library the children add.

## Checklist additions

- `736-001`: an unauthenticated delivery is not evidence and cannot claim the effect key; differing bodies under one `Message-Id` do not create a second effect; the development intake does not parse `Authentication-Results` or invent a `Pass`. The ceremony compiles into `TimeWarp.Mail.Inbound` with the issuer. A compilation check proves that caller can issue a credential and a host feature cannot. A consumed `BrowserConfirmation` or `Rejected` stays open for a strictly higher disposition.
- `736-002`: the purpose field is the action binding. Arguments are not stored on the row. The row stores `InboundReplyTrust.RecipientHash`. Every authentic token path compares that digest with `RecipientHash` of the aligned `From`, including when the local-part still contains the id. The raw addr-spec is not a match.
- `736-003`: the only production caller is internal `VerificationBoundary.Issue`, compiled into `TimeWarp.Mail.Inbound`. Do not make `Issue` public.
- `736-004`: commit a `RetrievePending` job before `200`, and attribute only when both aligned DKIM and DMARC are `pass`.

## Refactor proposal

None. The compilation check on 736-001 is the boundary. This task does not add an analyzer. `Profile.SetEmail` must not call `Issue`.

## Spec corrections

The goal is unchanged. The resolution text that contradicted invariant 1 is corrected.

- Original Decision 3 resolution: aligned DKIM with no DMARC record is acceptable, and grok-adversarial's "aligned DKIM or a real DMARC pass" was the recorded dissent. Change: that sentence is withdrawn. Attribution requires transport authentication, aligned DKIM pass, and DMARC pass. SPF-only DMARC is not enough. Gray, missing, and unavailable are not pass.
- Original Decision 5: one disposition per message, so the first delivery wins. Change: evidence rows stay separate from one effect. `Reconcile` is order-independent. A bad signature is not evidence and cannot claim the `Message-Id`. Retrieval is committed before acknowledgment, and a crash after `200` retries without another webhook.
- Original Design claim: a generated app cannot mint `VerifiedPrincipalEmail` because `Issue` is internal. Change: a separate assembly cannot call `Issue`. Feature code compiled into the web application assembly can. `Profile.SetEmail` must not call it.
- Original Decision 3 assembly sentence, including the correction above: `Issue` is internal to the web application assembly, and the production store compiles there. Change: the issuer and the ceremony share `TimeWarp.Mail.Inbound`. The web application is not a friend. A compilation check on 736-001 proves the caller can issue a credential and a host feature cannot.
- Original Decision 5 consumption sentence: after `Consumed`, later evidence is stored and the effect does not run again. Change: `Run` is true only when the reconciled rank is strictly higher. `BrowserConfirmation` and `Rejected` do not finalize. `NamedAction` and `UntrustedText` finalize their own effects and do not repeat. A higher disposition still runs once.
- Original Decision 2 and 736-002: the stored recipient hash is checked when the local-part was rewritten. Change: every authentic token path checks that hash against the aligned `From`, including an intact local-part. A different verified address of the same principal does not bind the original token.
- Original comparison after that change: the stored hash is compared with the aligned `From` string, and Decision 3 names a stored addr-spec. Change: the column is `InboundReplyTrust.RecipientHash` (64 lowercase hex characters, SHA-256 of the UTF-8 canonical addr-spec). `Decide` compares the 32 digest bytes with `RecipientHash` of the aligned `From`. A raw addr-spec does not bind. The local-part is case-sensitive. The domain is lowercased.
- Original evidence row: the outbound message has no threading fields, at `source/container-apps/web/platform/mail/email-message-application.cs`, constructor `(to, subject, body)`. Change: task 726-001 moved the type to `source/libraries/timewarp-mail/email-message.cs`. The constructor takes the threading fields, attachments, and a header bag. `From` stays a reserved header. Inbound attribution is `InboundReplyTrust`.
- Original Decision 2 resolution: `EmailMessage` still has no `ReplyTo`, and the constructor is `(to, subject, body)`. Change: `ReplyTo`, `MessageId`, `InReplyTo`, and `References` exist. The child that mints the id writes the `reply+` local-part into `ReplyTo`.
- Original Decision 6 resolution: the trust types sit beside `NonTransactionalSendGuard` and leave with the mail extraction. Change: that guard now lives in `TimeWarp.Mail`. The trust types stay in `platform/mail` until child 736-001 creates `TimeWarp.Mail.Inbound`. They do not move into the outbound assembly.
- Original Decision 5: neither task 728 nor task 731 has an `rfc/` yet. Change: both kitchens are in progress and contain an `rfc/`. This tree still has no job runner and no shared blob port.
- Original template row: exclusions at lines 63–65 name `timewarp-modules`, `timewarp-identity`, and `timewarp-402`, and there is no mail switch. Change: `timewarp-mail` is on that exclude list (lines 63–66). `UseMailPackages` is in root `Directory.Build.props` at lines 21 and 23. There is still no inbound template symbol.

## Learnings

The first restatement treated "do not trust raw From" as the whole sender rule and recorded three Grok ballots as the reviewer set. Invariant 1 requires a DMARC pass as well as aligned DKIM, and the task requires ballots from different models. This pass records claude-sonnet-5-6 session `21f95be1-df62-464b-801e-651814904ae6` and makes `Decide` take both verdicts. The earlier resolution that allowed a missing DMARC record is withdrawn.

## Review

- Round 1: ChangesRequested — M1 through M7. The earlier fix pass addressed them.
- Round 2: ChangesRequested — open M4, M8, M9. The earlier fix pass addressed them.
- Verify then failed on the merge with `origin/master` `ae2f39963`. This pass merges that ref and keeps both the extraction and the trust fold. The host runs verify, then review.
- Round 3: ChangesRequested — open M7, M10. This pass closes both.
- Round 4: Done
