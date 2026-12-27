# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: c578905db25ba1c26980c20cfd09f801b17676a0..a7c96eb69d78e0d85c1a9d1c25d120065d659c5e
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 0 | 1 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/feedback/ef-feedback-attachment-store-infrastructure.cs:129

Violation. RemoveExpiredUnlinkedAsync misread its own retried delete: after a lost commit reply the replay matched 0 rows, the attachment was left out of the result, and its stored file was never deleted. Fixed in 57e438019: the ExecuteDeleteAsync runs through PostgresSave.ExecuteAsync with a captured affected count, so a confirmed commit keeps the original count and an aborted attempt recomputes it. Recurrence: Expiry_returns_the_storage_key_after_a_lost_delete_reply expects the attachment and its storage key to be returned.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/authorization/ef-principal-agent-scope-store-infrastructure.cs:60

Opportunity. Four standalone saves outside the task's listed stores called SaveChangesAsync directly and did not handle replay: scope replacement, avatar delete, protected secret clear, and the unguarded site secret set. Fixed in 57e438019: all of them call PostgresSave.SaveAsync, which still defers to a caller-owned transaction on the guarded user-secret path. Lost-reply tests cover scope replacement, avatar delete, and secret insert, replace and clear. An analyzer that rejects a direct SaveChangesAsync outside a guarded body remains an optional separate task.

### M3 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/container-apps/web/platform/postgres/postgres-save-infrastructure.cs:6

Opportunity, hypothesis. After a Postgres crash, a transaction id whose WAL was never flushed can be handed out again. If another transaction takes that id and commits before this call's retry, pg_xact_status answers committed and a lost write is reported as saved. Possible fix: state the limit in the Design region, or store a per-call operation id. Wontfix rationale: it needs a crash, an unflushed commit and a reused id committing within a few seconds of retries, and per-row operation ids would need a schema change in every store. It was not reproduced. Recorded once; does not block.

## Reviewer summary

Round 2 reviewed the fix pass (fba9aed44..a7c96eb69) for M1 and M2. Both are fixed and I found nothing new, so no finding is open.

- **M1 (bug), fixed:** expiry cleanup now runs its delete through `PostgresSave.ExecuteAsync`. After a lost commit reply it still returns the attachment, so the handler deletes the stored file. A new lost-reply test covers this.
- **M2 (suggestion), fixed:** scope replacement, avatar delete, and the site secret set and clear now use `PostgresSave.SaveAsync`. New lost-reply tests cover scope replacement, avatar delete, and secret insert, replace and clear. The remaining direct `SaveChangesAsync` calls in the stores run inside a guarded or caller-owned transaction, or in `EfPrincipalRoleStore`, which already handles a replay.
- **M3 (nit), stays wontfix:** a rare transaction-id reuse after a Postgres crash. It was not reproduced.

I ran one targeted check on a suspected bug. Replacing scopes with a set that overlaps the old one makes EF track a deleted and an added row with the same key, and the save now defers accepting changes. A throwaway EF Core 11.0.1 in-memory program outside the repo (`dotnet run check.cs`) saved the right rows and left nothing pending, so there is no defect. It did not run against Postgres.

I ran no build, test suite or audit. The recorded Results show `dev build` with 0 warnings and 0 errors, all 9 retry tests passing in the fix pass, and `ganda repo audit` with 0 failures and one `written-paths` warning. The implementer's restatement matches the task, so I recorded no misread. I added the review disposition (accepted-exceptions) to `## Results` in `work.md` and left it unstaged for the host.

Optional follow-up: no build check stops a new store from calling `SaveChangesAsync` directly outside a guarded transaction. That could be a separate task.
