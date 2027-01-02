# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: da98e343cb946665c871f91c6907f298f74edc2c..5ba92be17ccd8505e6c2b23ebabeb4a2ba736cc1
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 4 | 0 |
| suggestion | 0 | 4 | 0 |
| nit | 0 | 1 | 2 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/feedback/feedback-blob-startup-check-server.cs:26

Violation: one attachment row without bytes stopped the host from starting. Fixed: the check records the store identity (postgres, file root or Azure container URI) in the single-row table feedback.blob_store and refuses only when it differs. The migration seeds 'postgres' when byte rows exist. The upload handler no longer deletes bytes when the row insert throws, so an ambiguous commit leaves at worst bytes without a row, which the task tolerates. Startup_Should_AllowMissingBytesButRefuseAChangedStore covers both outcomes.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/postgres/postgres-blob-store-infrastructure.cs:37

Violation: the bytea insert ran outside PostgresSave. Fixed: it runs in PostgresSave.ExecuteAsync and captures the affected row count in the closure. A confirmed commit keeps the first attempt's count, and an aborted attempt recomputes it, so our own write is not reported as AlreadyExists. Blob_put_returns_the_original_receipt_after_a_lost_reply puts through a store built on the intercepted context.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/blobs/memory-blob-store-tests.cs:76

Violation: required coverage was missing. Fixed: tests now cover startup start and refuse, a legacy two-segment key on Postgres (read, retire, refused re-put), and Azure over a fake HttpClientTransport. The Azure test asserts no commit on a signature or scan rejection, If-None-Match: *, both 409 BlobAlreadyExists and 412 mapping to AlreadyExists, and a zero-length tombstone after delete. Azure has not been run against a live account, and Results says so.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/blobs/file-blob-store-infrastructure.cs:67

Violation: filesystem uploads were renamed without a flush to disk. Fixed: PublishAsync flushes the stream and calls RandomAccess.FlushToDisk before dispose and rename. The Design region says the parent directory entry is not synced and depends on the filesystem.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/feedback/upload-feedback-attachment/upload-feedback-attachment-handler-application.cs:117

Opportunity: scan and name-conflict rejections shared the AttachmentUnavailable text. Fixed: AlreadyExists is 409, ScanRejected is 422 and ScanFailed is 503, each with its own text, and the default arm throws. Upload_Should_ExplainEachRejection loops over every BlobPutRejection value.

### M6 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/feedback/feedback-module-infrastructure.cs:20

Opportunity: Feedback's store was registered as the plain IBlobStore. Fixed: both modules register it under the key FeedbackAttachmentContent.Slice and every Feedback handler requests that key. The selection tests assert that an unkeyed IBlobStore does not resolve.

### M7 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/blobs/azure-blob-store-infrastructure.cs:51

Opportunity: Azure uploads made many small sequential requests. Fixed: blocks are up to 4 MiB, staged without an extra copy, and container creation is shared and retried only after a fault or cancel. The fake transport test asserts 2 blocks for a 5 MiB upload and one container request across all puts.

### M8 — Severity: suggestion — Status: fixed

- Axis: general
- Location: skills/tw-deploy/SKILL.md:367

Opportunity: documentation drift. Fixed: tw-deploy and the feedback attachments guide describe the BlobStore settings, the legacy fallbacks, the startup refusal, and a copy procedure that preserves exact keys and zero-length tombstones and then updates the marker. tw-slice-isolation uses the keyed port as its example. Container-name errors name the setting that supplied the value.

### M9 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/feedback/feedback-attachment-bytes-model.cs:1

Opportunity: FeedbackAttachmentBytes.Create had no production caller. Fixed: the partial file and its two assertions are deleted, tw-aggregate-pattern is updated, and no reference to the deleted file or factory remains outside kanban.

### M10 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/container-apps/web/features/feedback/feedback-blob-startup-check-server.cs:27

Violation, constructed. A provider switch made in the same release as this upgrade is not refused for a host that was on Azure. Trigger (constructed): attachment rows exist, feedback_attachment_bytes is empty, no marker is recorded, and the host first boots on BlobStore:Root or Postgres. The check then records the new store as the original. I found no Azure connection string in the org repos' checked-in configuration, and the appsettings files I read leave it empty. Impact: the old Azure attachments show as no longer stored until the operator switches back and corrects the marker. Fix: when attachment rows exist without byte rows, have the migration record an unknown-store marker that only an Azure identity or an explicit copy migration may replace. Recurrence: a startup test with rows and no marker. Wontfix: constructed trigger, recorded once. The Design region, tw-deploy and the guide tell operators to upgrade on the original store first.

### M11 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/container-apps/web/features/feedback/feedback-blob-startup-check-server.cs:27

Opportunity. The marker insert uses Database.ExecuteSqlAsync, which does not enter the retrying execution strategy (established by the round 1 decompile for M2). Trigger (produced): the Postgres connection drops between the retried site settings seed and this insert. Impact: that boot fails and needs a restart. Fix: wrap the insert in PostgresSave.ExecuteAsync. Recurrence: an analyzer or banned-symbol entry for raw ExecuteSqlAsync outside PostgresSave. Wontfix: the window is very short, the statement is idempotent, and a restart recovers, so it should not hold the walk.

## Reviewer summary

Round 2 reviewed the fix delta 5524aa5a1..8dfd5fc02 at branch tip 5ba92be17 (the tip commit only adds a work.md line). All nine round 1 findings are fixed and nothing is open.

What changed for each:
- **M1:** startup now compares a store identity recorded in the database instead of checking every file, so a missing file no longer stops the host.
- **M2:** the Postgres byte insert runs through PostgresSave, and a test loses the commit reply on the blob store's own context.
- **M3:** new tests cover the startup refusal, a legacy key on Postgres, and Azure through a fake HTTP transport.
- **M4:** filesystem writes are flushed to disk before the rename.
- **M5 and M6:** each rejection has its own problem response, and the store is registered under the key `feedback`.
- **M7:** Azure stages blocks of up to 4 MiB and shares container creation after the first success.
- **M8 and M9:** the docs and skills match the code, and the unused factory is gone.

I added two nits, both marked wontfix, so the disposition is accepted-exceptions:
- **M10:** an Azure host that upgrades and changes provider in the same release is not refused, because no store identity has been recorded yet. I found no Azure connection string in the org repos' checked-in configuration, and the docs say to upgrade on the original store first.
- **M11:** the startup marker insert has no retry if the connection drops at that moment. A restart recovers.

I ran no build, test or audit gates and no targeted check. The recorded results cover the build, 57 tests across eight selections, the SmokeNoPostgres template smoke, skill lint and the audit. Azure has still not been run against a live account.

I added the disposition to Results in work.md and wrote review/disposition.md. Both are unstaged for the host. The restatement matches the task, so there is no misread to record.
