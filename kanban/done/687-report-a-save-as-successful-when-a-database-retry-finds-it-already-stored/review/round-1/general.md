# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: a209ef951554f84a9320fec440c6c4c693998737..c578905db25ba1c26980c20cfd09f801b17676a0
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/container-apps/web/features/feedback/ef-feedback-attachment-store-infrastructure.cs:129

Violation. RemoveExpiredUnlinkedAsync still misreads its own retried write. TryLinkAsync in the same store had the same affected-row check and was fixed here; this one was missed, although the task names the attachment store. Trigger (produced): the connection drops after the ExecuteDeleteAsync for an expired attachment commits. The retry policy replays the delete, it matches 0 rows, and the attachment is left out of `removed`. Impact: UploadFeedbackAttachment.Handler deletes blobs only for the returned attachments, so the row is gone and its stored file (up to 5 MiB) is never deleted. Nothing logs its key, unlike the handler's documented blob-delete failure. Fix: run the ExecuteDeleteAsync through PostgresSave.ExecuteAsync and capture `affected`, as TryLinkAsync does. Recurrence: add a lost-reply case to postgres-save-retry-tests.cs that expects the expired attachment to be returned.

### M2 — Severity: suggestion — Status: open

- Location: source/container-apps/web/platform/authorization/ef-principal-agent-scope-store-infrastructure.cs:60

Opportunity. The corrected retry policy Design says to use PostgresSave at the transaction boundary unless the write already handles replay. Four standalone saves still call SaveChangesAsync directly and do not handle replay: EfPrincipalAgentScopeStore.SetScopesAsync (:60), EfProfileAvatarStore.DeleteAsync (ef-profile-avatar-store-infrastructure.cs:111), EfProtectedSecretStore.ClearAsync (ef-protected-secret-store-infrastructure.cs:157), and the EfProtectedSecretStore.SetAsync path that skips the principal guard, used for the site chat key (:93, :100, :115). These stores are not in the task's list, so this is not a missed requirement. Trigger (produced): a lost commit reply. Impact: a replayed delete matches 0 rows and throws DbUpdateConcurrencyException, so a completed clear, avatar delete or scope change is reported as a server error. A first site chat key insert is reported as Replaced instead of Inserted. Fix: replace those calls with PostgresSave.SaveAsync, which already defers to a caller-owned transaction, so the guarded secret path is unaffected. Recurrence: a build check or analyzer that rejects a direct SaveChangesAsync in an Ef*Store outside a guarded body would keep the rule; that check can be a separate task.

### M3 — Severity: nit — Status: wontfix

- Location: source/container-apps/web/platform/postgres/postgres-save-infrastructure.cs:6

Opportunity, hypothesis. The Design region says the transaction id identifies this attempt even against another writer. After a Postgres crash (not a clean restart), an id whose WAL was never flushed can be handed out again. If the server crashes before the commit record is flushed, and another transaction takes the same id and commits before this call's retry, pg_xact_status answers committed and a lost write is reported as saved. This comes from the reviewer's knowledge of PostgreSQL; it was not reproduced, and web search was denied. Possible fix: state the limit in the Design region, or store a per-call operation id as EfPaymentReferenceStore does. A crash test that kills Postgres between the write and the WAL flush would settle it. Wontfix rationale: it needs a crash, an unflushed commit and a reused id committing within a few seconds of retries. An id not yet reused makes Postgres raise an error, so that case fails closed. Per-row operation ids would need a schema change in every store. Recorded once; does not block.

## Reviewer notes

Reviewed the full product diff, all eight listed stores, PrincipalWriteGuard, EfMergeBoundary, EfCreditLedger, EfPrincipalRoleStore, AggregateDbContext, the upload and passkey registration handlers, the source findings RR-slices-02 and RR-x-02, the new tests, and the recorded Results.

The helper is correct on the paths read. The transaction id is captured only after the body returns and is kept through transient failures while checking the outcome. It is cleared only when Postgres reports the transaction aborted. The in-progress case throws TimeoutException, which I expect the Npgsql strategy to retry. An unknown status fails closed. Deferring AcceptAllChanges keeps the original concurrency values for a replay, and AggregateDbContext derives the next version from the original value, so a replay does not advance it twice. Guarded writes clear the tracker and reload on a real replay, and keep their first result when the commit is confirmed. Store code that catches a unique violation inside the guard relies on EF's automatic savepoints, so the added transaction id query still runs.

EfCreditLedger and EfPrincipalRoleStore were rightly left alone. The first-administrator claim can still return false after its own lost reply, but the grant is durable, both callers ignore the result, and the Design region records it.

The tests exercise the production retry policy with a lost reply after commit and include real duplicates, real conflicts and an identical competing commit. The recorded gates cover the change. The gaps are one affected-row check in the attachment store (M1) and four saves outside the listed stores that do not follow the newly written rule (M2). M3 records a rare limit of transaction ids after a crash. The restatement matches the task.
