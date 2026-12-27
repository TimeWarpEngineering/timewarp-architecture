# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: a209ef951554f84a9320fec440c6c4c693998737..c578905db25ba1c26980c20cfd09f801b17676a0
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 1 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/features/feedback/ef-feedback-attachment-store-infrastructure.cs:129

Violation. RemoveExpiredUnlinkedAsync still misreads its own retried write. TryLinkAsync in the same store had the same affected-row check and was fixed here; this one was missed, although the task names the attachment store. Trigger (produced): the connection drops after the ExecuteDeleteAsync for an expired attachment commits. The retry policy replays the delete, it matches 0 rows, and the attachment is left out of `removed`. Impact: UploadFeedbackAttachment.Handler deletes blobs only for the returned attachments, so the row is gone and its stored file (up to 5 MiB) is never deleted. Nothing logs its key, unlike the handler's documented blob-delete failure. Fix: run the ExecuteDeleteAsync through PostgresSave.ExecuteAsync and capture `affected`, as TryLinkAsync does. Recurrence: add a lost-reply case to postgres-save-retry-tests.cs that expects the expired attachment to be returned.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/platform/authorization/ef-principal-agent-scope-store-infrastructure.cs:60

Opportunity. The corrected retry policy Design says to use PostgresSave at the transaction boundary unless the write already handles replay. Four standalone saves still call SaveChangesAsync directly and do not handle replay: EfPrincipalAgentScopeStore.SetScopesAsync (:60), EfProfileAvatarStore.DeleteAsync (ef-profile-avatar-store-infrastructure.cs:111), EfProtectedSecretStore.ClearAsync (ef-protected-secret-store-infrastructure.cs:157), and the EfProtectedSecretStore.SetAsync path that skips the principal guard, used for the site chat key (:93, :100, :115). These stores are not in the task's list, so this is not a missed requirement. Trigger (produced): a lost commit reply. Impact: a replayed delete matches 0 rows and throws DbUpdateConcurrencyException, so a completed clear, avatar delete or scope change is reported as a server error. A first site chat key insert is reported as Replaced instead of Inserted. Fix: replace those calls with PostgresSave.SaveAsync, which already defers to a caller-owned transaction, so the guarded secret path is unaffected. Recurrence: a build check or analyzer that rejects a direct SaveChangesAsync in an Ef*Store outside a guarded body would keep the rule; that check can be a separate task.

### M3 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/container-apps/web/platform/postgres/postgres-save-infrastructure.cs:6

Opportunity, hypothesis. The Design region says the transaction id identifies this attempt even against another writer. After a Postgres crash (not a clean restart), an id whose WAL was never flushed can be handed out again. If the server crashes before the commit record is flushed, and another transaction takes the same id and commits before this call's retry, pg_xact_status answers committed and a lost write is reported as saved. This comes from the reviewer's knowledge of PostgreSQL; it was not reproduced, and web search was denied. Possible fix: state the limit in the Design region, or store a per-call operation id as EfPaymentReferenceStore does. A crash test that kills Postgres between the write and the WAL flush would settle it. Wontfix rationale: it needs a crash, an unflushed commit and a reused id committing within a few seconds of retries. An id not yet reused makes Postgres raise an error, so that case fails closed. Per-row operation ids would need a schema change in every store. Recorded once; does not block.

## Reviewer summary

Round 1 reviewed commit c578905d against master, the task, and the implementer's restatement. The restatement matches the task, so no misread was recorded.

The shared helper `PostgresSave` is sound. It records the Postgres transaction id before commit and asks Postgres for that transaction's outcome on retry, before writing anything again. A real duplicate or conflict is therefore still refused. I read every caller: standalone saves, writes behind the principal guard, writes inside a caller-owned transaction, the merge boundary and the credit ledger. The retry policy's Design sentence is corrected. The tests cover an insert and an update in all eight listed stores, the first administrator, the kept upload, and an aborted save racing an identical one.

Two findings are open:
- **M1 (bug):** the attachment store's expiry cleanup still misreads a retried delete, so the stored file is left behind for good.
- **M2 (suggestion):** four saves outside the listed stores still use the plain save, which goes against the rule this change writes down.

One nit, M3, is `wontfix`: a rare transaction-id reuse after a database crash. It comes from my knowledge of PostgreSQL, and I could not check it because web search was denied.

I ran no build, test or audit. The recorded Results show `dev build` with 0 warnings and 0 errors, the affected suites passing, and `ganda repo audit` with 0 failures and one `written-paths` warning. No review disposition is in `work.md` yet, because the review is not finished.

## Reviewer detail

fix pass needed for open findings M1, M2
