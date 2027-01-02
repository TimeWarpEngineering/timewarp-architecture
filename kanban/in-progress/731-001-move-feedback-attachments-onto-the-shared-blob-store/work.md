## Goal (implementer restatement)

Move `Features.Feedback` attachment bytes onto `IBlobStore` from task 731. The port, the memory store, and the receipt already exist under `source/container-apps/web/platform/blobs`. This task adds the Azure, filesystem, and Postgres adapters and points Feedback at a store bound to the slice token `feedback`. Do not re-open the RFC. Locate it with `find kanban -type f -path '*/731-rfc-shared-blob-storage-document-import-export-pipeline/rfc/rfc.md'` (exactly one match). Decision 1 refined and Decision 2 refined are binding.

No new `.template.config/template.json` symbol. Do not add `AWSSDK.S3`. Do not add an antivirus daemon. Do not add an EF foreign key from the byte row to the attachment. Do not add a cross-slice sweeper; task 728 owns that.

- Azure adapter streams into uncommitted blocks and commits only after the signature, the hash, and the optional scan succeed. A filesystem root uses a temp file renamed into place. Postgres `bytea` stays buffered. The caller's key is not readable before that commit
- Select Azure when a connection string is set, filesystem when `BlobStore:Root` is set, Postgres `bytea` when `postgres` is on and neither of those is set, and Memory only when `BlobStore:Provider` is `Memory`. Two configured providers fail startup. Memory fails startup when any durable blob-metadata rows are registered
- Keep honoring `FeedbackAttachments:ConnectionString` until this migration reads `BlobStore:ConnectionString`. A provider switch while objects exist refuses startup unless a copy migration has run
- Bind Feedback to one `IBlobStore` for slice `feedback`. Callers pass scope and name only. Puts are create-only. Existing `{owner:N}/{attachment:N}` keys stay readable. New writes use `{feedback}/{scope}/{name}`. Widen `StorageKey` or add a column: `MaxLength` 80 does not fit the three-segment key
- Empty, over-cap, and signature mismatch write nothing. A null scanner is success. A scanner that returns false is `ScanRejected`. A scanner that throws is `ScanFailed`. `OperationCanceledException` still propagates
- Leave Feedback's module registration inside `#if postgres`. `SmokeNoPostgres` still builds. `Azure.Storage.Blobs` stays a direct reference of `web-infrastructure`
- Delete retires the name on Azure, filesystem, and Postgres. A later put is `AlreadyExists` and does not replace the bytes a receipt already named. Reject a default `BlobName` before building a key
- A bounded read asks for the remaining allowance plus one byte and does not fill a larger buffer past that allowance
- Untrusted downloads set `Content-Disposition: attachment` and `X-Content-Type-Options: nosniff`. A sniffed type is not inline. The only inline response is Feedback's existing verified image path (png, jpeg, gif, webp) for `img src`, and that response also sets `nosniff`. Response-header tests cover an untrusted download and that image path

`IFeedbackAttachmentBlobStore` goes away with this move. Other slices call `IBlobStore`, not a Feedback type. The tolerated leftover is still bytes without a row. A row without bytes is still forbidden. Retention stays on the feature: unlinked objects older than `PendingLifetime` are deleted by Feedback, in the same order as today (row, then bytes).

## Session

Sat Jan  2 07:34:43 UTC 2027

Read the resolution of 731, including corrected invariant 2 and refined decisions 1 and 2. The owner segment is parsed from the stored key because account merges can change ownership. Nonempty uploads let each durable adapter use a zero-length object as a permanent tombstone. Copy migrations must carry these tombstones too.

The signature and scanner take contiguous content, so the shared reader retains the bounded body for validation while staging chunks. Azure commits a unique block list conditionally. Filesystem writes publish by a same-directory move. Postgres uses the existing independent payload table with conflict-free insert. Review M1 replaced the original per-object startup scan with a database marker. The first upgrade must use the original store because older Azure deployments have no recorded endpoint. The copy migration owns byte verification and marker updates.

The claim had no restored EF assets. Restored projects and ran `./bin/dev db add-migration SharedBlobKeys`. Reviewed both alterations and the snapshot. Up widens both keys to 162. A rollback to 80 requires migrating longer keys first.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2027-01-02T08:26:08Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session e17c4166-7075-48f6-ac23-f3e06908011f, max-turns 200, artifacts verdict.json — 2027-01-02T08:30:27Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2027-01-02T08:49:50Z

### Round 1 fixes

- M1 and M3. Store identity is independent of file presence. Added a host startup test and a Postgres legacy key round trip. An ambiguous metadata commit leaves an orphan at worst because the handler keeps the bytes.
- M2. PostgresSave verifies the insert transaction after a lost reply. The retry test intercepts the blob context itself.
- M4. Flush the file buffer and disk handle before rename. Directory entry durability still depends on filesystem settings.
- M5 and M6. Tests cover every rejection and verify that the keyed Feedback store cannot be resolved without a key.
- M7 and M3. Azure stages up to 4 MiB at a time and shares container initialization. The fake transport checks rejection, conditional publication, conflicts and retirement.
- M8 and M9. Updated the guide, deployment and slice examples, container diagnostics and row model guidance. Removed the unused factory and its tests.

## Results

Feedback now writes through the shared slice-bound blob store. Azure stages blocks, the filesystem publishes by rename, and Postgres inserts buffered bytes without overwriting receipts. The migration widens both storage keys while keeping legacy downloads readable. Startup rejects conflicting providers, volatile storage behind durable metadata, and changes to the recorded provider, root or container. Missing individual files stay visible as unavailable. Text downloads remain attachments and verified images retain inline display with nosniff.

### How to validate

Smoke upload a text file and a PNG, download both, then remove an unlinked upload. Expect attachment and inline respectively, both with nosniff, and a missing file after removal. Restart with an empty filesystem root against existing attachment rows. Expect startup refusal until the copy migration verifies the objects, including zero-length tombstones, and updates the marker. Restart with a missing file on the original provider and expect the host to start.

- `./bin/dev regenerate-generated` passed. Only the key length golden changed.
- `./bin/dev build` passed with zero errors and zero warnings after correcting the durable flush and test identifiers.
- `./bin/dev test source/container-apps/web/features/feedback/feedback-attachment-tests.cs source/container-apps/web/platform/blobs/memory-blob-store-tests.cs tests/container-apps/web/web-domain-tests/domain-model/feedback-attachment-bytes-model-definition-tests.cs tests/container-apps/web/web-infrastructure-tests/feedback-postgres-persistence-tests.cs tests/container-apps/web/web-infrastructure-tests/postgres-save-retry-tests.cs tests/container-apps/web/web-server-integration-tests/features/feedback/feedback-attachment-blob-mode-tests.cs tests/container-apps/web/web-server-integration-tests/features/feedback/upload-feedback-attachment-endpoint-tests.cs tests/container-apps/web/web-spa-playwright-tests/feedback-missing-file-playwright-tests.cs` passed all eight selections, 57 tests. The two source runfiles ran directly and the CLI filtered the other six by class in their test projects.
- `source/container-apps/web/features/feedback/feedback-attachment-tests.cs` passed 17 tests.
- `source/container-apps/web/platform/blobs/memory-blob-store-tests.cs` passed 8 tests.
- `tests/container-apps/web/web-domain-tests/domain-model/feedback-attachment-bytes-model-definition-tests.cs` passed 1 test.
- `tests/container-apps/web/web-infrastructure-tests/feedback-postgres-persistence-tests.cs` passed 9 tests.
- `tests/container-apps/web/web-infrastructure-tests/postgres-save-retry-tests.cs` passed 10 tests.
- `tests/container-apps/web/web-server-integration-tests/features/feedback/feedback-attachment-blob-mode-tests.cs` passed 6 tests.
- `tests/container-apps/web/web-server-integration-tests/features/feedback/upload-feedback-attachment-endpoint-tests.cs` passed 5 tests.
- `tests/container-apps/web/web-spa-playwright-tests/feedback-missing-file-playwright-tests.cs` passed 1 test.
- `feedback-attachment-world-tests.cs` is a shared include without a JARIBU_MULTI entry point. Compiled and exercised through feedback-attachment-tests.cs.
- `feedback-postgres-stores-tests.cs` is a shared include without a JARIBU_MULTI entry point. Compiled and exercised through feedback-attachment-tests.cs.
- `./bin/dev check-version` passed for 2.0.0-beta.56.
- `./bin/dev template-smoke --variant SmokeNoPostgres` passed on rerun, including the generated CLI, standalone tests and family checks. The first run built successfully but the weather test collided with another test on port 30755.
- Azure requests use a fake HTTP transport. No live Azure account was used.
- `./bin/dev lint-skills` passed all 19 skills after shortening the deployment section.
- `ganda repo audit --fix` passed 48 checks with zero failures and six warnings. No files changed.
- Review disposition for round 1. Addressed M1 through M9 in the fix pass. See the session notes above.
- Review disposition after round 2 (effort 2, general axis): accepted-exceptions with zero open. Fixed 4 bugs, 4 suggestions and 1 nit (M1 to M9). Two nits are `wontfix`: M10 (a provider switch in the same release as the upgrade is not refused for an Azure host) and M11 (the startup marker insert has no retry). Rationale is in `review/disposition.md`.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6, M7, M8, M9
- Round 2: Done
