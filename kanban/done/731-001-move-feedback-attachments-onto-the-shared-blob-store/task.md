# Move feedback attachments onto the shared blob store

Lands-with: 731

## Description

Move `Features.Feedback` attachment bytes onto `IBlobStore` from task 731. The port, the memory store, and the receipt already exist under `source/container-apps/web/platform/blobs`. This task adds the Azure, filesystem, and Postgres adapters and points Feedback at a store bound to the slice token `feedback`. Do not re-open the RFC. Locate it with `find kanban -type f -path '*/731-rfc-shared-blob-storage-document-import-export-pipeline/rfc/rfc.md'` (exactly one match). Decision 1 refined and Decision 2 refined are binding.

No new `.template.config/template.json` symbol. Do not add `AWSSDK.S3`. Do not add an antivirus daemon. Do not add an EF foreign key from the byte row to the attachment. Do not add a cross-slice sweeper; task 728 owns that.

## Checklist

- [x] Azure adapter streams into uncommitted blocks and commits only after the signature, the hash, and the optional scan succeed. A filesystem root uses a temp file renamed into place. Postgres `bytea` stays buffered. The caller's key is not readable before that commit
- [x] Select Azure when a connection string is set, filesystem when `BlobStore:Root` is set, Postgres `bytea` when `postgres` is on and neither of those is set, and Memory only when `BlobStore:Provider` is `Memory`. Two configured providers fail startup. Memory fails startup when any durable blob-metadata rows are registered
- [x] Keep honoring `FeedbackAttachments:ConnectionString` until this migration reads `BlobStore:ConnectionString`. A provider switch while objects exist refuses startup unless a copy migration has run
- [x] Bind Feedback to one `IBlobStore` for slice `feedback`. Callers pass scope and name only. Puts are create-only. Existing `{owner:N}/{attachment:N}` keys stay readable. New writes use `{feedback}/{scope}/{name}`. Widen `StorageKey` or add a column: `MaxLength` 80 does not fit the three-segment key
- [x] Empty, over-cap, and signature mismatch write nothing. A null scanner is success. A scanner that returns false is `ScanRejected`. A scanner that throws is `ScanFailed`. `OperationCanceledException` still propagates
- [x] Leave Feedback's module registration inside `#if postgres`. `SmokeNoPostgres` still builds. `Azure.Storage.Blobs` stays a direct reference of `web-infrastructure`
- [x] Delete retires the name on Azure, filesystem, and Postgres. A later put is `AlreadyExists` and does not replace the bytes a receipt already named. Reject a default `BlobName` before building a key
- [x] A bounded read asks for the remaining allowance plus one byte and does not fill a larger buffer past that allowance
- [x] Untrusted downloads set `Content-Disposition: attachment` and `X-Content-Type-Options: nosniff`. A sniffed type is not inline. The only inline response is Feedback's existing verified image path (png, jpeg, gif, webp) for `img src`, and that response also sets `nosniff`. Response-header tests cover an untrusted download and that image path

## Notes

`IFeedbackAttachmentBlobStore` goes away with this move. Other slices call `IBlobStore`, not a Feedback type. The tolerated leftover is still bytes without a row. A row without bytes is still forbidden. Retention stays on the feature: unlinked objects older than `PendingLifetime` are deleted by Feedback, in the same order as today (row, then bytes).
