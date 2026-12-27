# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: c578905db25ba1c26980c20cfd09f801b17676a0..a7c96eb69d78e0d85c1a9d1c25d120065d659c5e
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/web/features/feedback/ef-feedback-attachment-store-infrastructure.cs:129

Violation. RemoveExpiredUnlinkedAsync misread its own retried delete: after a lost commit reply the replay matched 0 rows, the attachment was left out of the result, and its stored file was never deleted. Fixed in 57e438019: the ExecuteDeleteAsync runs through PostgresSave.ExecuteAsync with a captured affected count, so a confirmed commit keeps the original count and an aborted attempt recomputes it. Recurrence: Expiry_returns_the_storage_key_after_a_lost_delete_reply expects the attachment and its storage key to be returned.

### M2 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/platform/authorization/ef-principal-agent-scope-store-infrastructure.cs:60

Opportunity. Four standalone saves outside the task's listed stores called SaveChangesAsync directly and did not handle replay: scope replacement, avatar delete, protected secret clear, and the unguarded site secret set. Fixed in 57e438019: all of them call PostgresSave.SaveAsync, which still defers to a caller-owned transaction on the guarded user-secret path. Lost-reply tests cover scope replacement, avatar delete, and secret insert, replace and clear. An analyzer that rejects a direct SaveChangesAsync outside a guarded body remains an optional separate task.

### M3 — Severity: nit — Status: wontfix

- Location: source/container-apps/web/platform/postgres/postgres-save-infrastructure.cs:6

Opportunity, hypothesis. After a Postgres crash, a transaction id whose WAL was never flushed can be handed out again. If another transaction takes that id and commits before this call's retry, pg_xact_status answers committed and a lost write is reported as saved. Possible fix: state the limit in the Design region, or store a per-call operation id. Wontfix rationale: it needs a crash, an unflushed commit and a reused id committing within a few seconds of retries, and per-row operation ids would need a schema change in every store. It was not reproduced. Recorded once; does not block.

## Reviewer notes

Reviewed the fix delta fba9aed44..a7c96eb69: the attachment, avatar, agent-scope and protected-secret stores, the three new retry tests, and the updated Results record. Also re-read PostgresSave and PrincipalWriteGuard, and listed every remaining SaveChangesAsync, ExecuteUpdateAsync and ExecuteDeleteAsync call under the web app. M1 and M2 are resolved. The secret store's unique-violation fallback still works, because the failed standalone save rolls back its own transaction before the winner row is reloaded and replaced. One suspected bug was checked with a targeted command, a throwaway EF Core 11.0.1 in-memory program run outside the repo with `dotnet run check.cs`. The reason was that replacing scopes with an overlapping set tracks a deleted and an added row with the same key, while SaveAsync defers accepting changes. The rows saved were correct, every entry ended Unchanged, and a second save wrote nothing. The recorded build, test and audit results cover the change. No new findings.
