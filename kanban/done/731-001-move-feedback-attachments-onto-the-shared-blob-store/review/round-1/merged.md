# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 9b93d7a0c489e6f3df2c05a8600edad5db426734..da98e343cb946665c871f91c6907f298f74edc2c
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 4 | 0 | 0 |
| suggestion | 4 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/features/feedback/feedback-blob-startup-check-server.cs:29

Violation. The startup check treats every attachment row without matching bytes as a provider switch and throws, so the web server does not start. Trigger (produced): task 522 records two production feedback items whose attachment bytes were lost before task 352, and it deliberately left those rows in place with IsFilePresent derived on every read. That host fails to boot on this build with no provider change. Two more produced triggers: (a) during a rolling start another replica removes an attachment after the row list is loaded and before its length is read; (b) AddAsync commits but throws, for example on a cancel during commit, and the upload handler then retires the blob, leaving a row without bytes. Impact: one missing file takes down the whole app, and the missing-file state that GetFeedback, FeedbackBody.razor and the Playwright test support becomes unreachable after a restart. The check also makes at least one sequential store call per attachment, two for a legacy key, on every boot. Fix: detect the provider switch itself. For example, persist the identity of the store in use (provider kind plus container or root) in the database, refuse when it differs while attachment rows exist, and have the copy migration update it. An individual missing object must not stop startup. Recurrence: a boot test with one row whose bytes are gone and an unchanged provider (starts), and one with a changed provider (refuses).

### M2 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/platform/postgres/postgres-blob-store-infrastructure.cs:33

Violation. The bytea insert runs through Database.ExecuteSqlAsync outside PostgresSave. The PostgresRetryPolicy Design region says to use PostgresSave at the transaction boundary unless the write already handles replay, and the deleted EfFeedbackAttachmentBlobStore did use PostgresSave.SaveAsync. Checked with one targeted read-only command, `ilspycmd -t Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions` on the referenced EF Core Relational package: ExecuteSqlRawAsync calls RelationalCommand.ExecuteNonQueryAsync directly and never enters the execution strategy. Trigger (produced): the connection drops or Postgres restarts during the insert, or the commit reply is lost. Impact: the upload fails with an unhandled error where it used to recover, and a lost reply also leaves bytes with no row. Simply wrapping it in a plain retry would be wrong too, because ON CONFLICT DO NOTHING returns 0 on replay and would report AlreadyExists for our own write. Fix: run the insert inside PostgresSave.ExecuteAsync and capture the affected row count in the closure, as EfFeedbackAttachmentStore.TryLinkAsync does. Recurrence: a LoseReplyAsync test that puts through a PostgresBlobStore built on the intercepted context. The current upload retry test gives the blob store a separate context without the interceptor, so it cannot see this.

### M3 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/features/feedback/feedback-blob-startup-check-server.cs:12

Violation: required coverage is missing for ticked checklist items. (1) No test references FeedbackBlobStartupCheck, so the refusal on a provider switch is unproven, and M1 went unnoticed. (2) No Postgres test seeds an old two-segment {owner:N}/{attachment:N} row and then reads it, deletes it, and re-puts it. Only the filesystem store has a legacy-key test, although Postgres holds the existing rows in the default configuration. (3) AzureBlobStore is only constructed, never exercised. Results says the block upload and deletion path still needs a live smoke test, yet the checklist ticks uncommitted blocks, create-only commit, and name retirement on Azure. Trigger: any regression in the 404, 409 or 412 handling or in legacy resolution. Impact: it ships green. Fix: add startup tests for refuse and start, a Postgres legacy-key test, and Azure tests using a fake HttpPipelineTransport passed through BlobClientOptions. The Azure tests should assert that nothing is committed on a signature or scan rejection, that commit sends If-None-Match: *, that a 409 BlobAlreadyExists maps to AlreadyExists, and that delete leaves a zero-length blob. Recurrence: one shared adapter contract test run over the filesystem, Postgres and Azure stores.

### M4 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/platform/blobs/file-blob-store-infrastructure.cs:46

Violation. FileBlobStore disposes the temp file and renames it without flushing to disk, then returns a receipt, and the caller commits the attachment row to Postgres, which is durable. Trigger (produced): a power loss or host crash shortly after an upload. An application crash alone does not cause it. Impact: the renamed file can come back missing, truncated or zero-length while the row survives, which is the row-without-bytes state RFC invariant 6 forbids. A zero-length file is also read as a tombstone, so the name is permanently retired. With M1 unfixed, it then blocks startup as well. Fix: call fileStream.Flush(flushToDisk: true) before the dispose in PublishAsync. State in a Design region that the receipt requires durable bytes, and whether the directory entry is also synced. Recurrence: that Design region; a unit test cannot simulate power loss.

### M5 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/features/feedback/upload-feedback-attachment/upload-feedback-attachment-handler-application.cs:122

Opportunity. The default switch arm maps AlreadyExists, ScanRejected and ScanFailed to AttachmentUnavailable, a 400 saying attachments are no longer available, pending uploads expire after 24 hours, and to attach the file again. Trigger: AlreadyExists can be produced when the Azure SDK retries a commit whose reply was lost, because the conditional commit then returns 409 for our own blob. The scan results occur as soon as a host registers the IBlobContentScanner this change accepts. Impact: a rejected file tells the user to attach it again, a broken scanner looks like the user's mistake, and the text describes an expiry that did not happen. Fix: give each rejection its own problem, for example 422 for ScanRejected, 503 for ScanFailed and 409 for AlreadyExists, and list every enum member with a throwing default. Recurrence: a handler test that covers each BlobPutRejection value.

### M6 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/features/feedback/feedback-module-infrastructure.cs:43

Opportunity. The store bound to slice feedback is registered as the plain, unkeyed IBlobStore in both FeedbackModule and PostgresDbModule. The task says other slices call IBlobStore, and sibling task 731-002 builds its pending import blobs on it. Any other slice that injects IBlobStore silently gets Feedback's store and writes under feedback/{scope}/{name}, which defeats the RFC rule that one store instance is bound to one slice. Nothing fails at compile time or startup. Fix: register the store keyed by slice token (AddKeyed with "feedback") and have the Feedback handlers request that key, or register a small factory that takes the slice, so the provider choice also lives in one place instead of being split across two modules. Recurrence: with only keyed registrations, an unkeyed injection fails Development's build-time DI validation.

### M7 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/platform/blobs/azure-blob-store-infrastructure.cs:37

Opportunity (performance, read from the code, not measured). Each chunk read by BlobUpload becomes its own sequential StageBlock request. The buffer is ArrayPool Rent(81920), which yields 128 KiB, so a 5 MiB upload makes about 40 sequential round trips plus the commit, where the old store made a single upload call. Each chunk is also copied with chunk.ToArray(), and CreateIfNotExistsAsync now runs on every put, where the old store remembered that the container was ready. Impact: slower Azure uploads, growing with latency and file size. Fix: collect chunks into blocks of a few MiB before staging, and create the container once per store instance. Recurrence: with the fake transport from M3, assert the number of requests for a maximum-size upload.

### M8 — Severity: suggestion — Status: open

- Axis: general
- Location: skills/tw-deploy/SKILL.md:366

Opportunity: documentation drift, including in skills that ship to generated apps. tw-deploy names only FeedbackAttachments__ConnectionString. It says nothing of BlobStore__ConnectionString, BlobStore__Root, BlobStore__ContainerName or BlobStore__Provider, of the startup refusal after a provider switch, or that a copy must preserve keys and include the zero-length tombstones. That last rule is recorded only in this task's work.md. tw-slice-isolation line 165 still uses the deleted IFeedbackAttachmentBlobStore as its example. documentation/developer/guides/feedback-attachments.md names the deleted Azure and Ef stores, the old two-segment key shape, and a selection table without the filesystem option. The container-name errors in feedback-module-infrastructure.cs lines 51 to 67 blame FeedbackAttachments:ContainerName even when the value came from BlobStore:ContainerName. Trigger: an operator switches provider from these instructions. Impact: startup refuses with no documented way to satisfy it, or the copy drops tombstones and retired names become reusable. Fix: update the two skills and the guide, and name the key that supplied the bad value in the error.

### M9 — Severity: nit — Status: open

- Axis: general
- Location: source/container-apps/web/features/feedback/feedback-attachment-bytes-domain.cs:19

Opportunity: deletion. FeedbackAttachmentBytes.Create has no production caller now that PostgresBlobStore inserts with SQL. Only feedback-attachment-bytes-model-definition-tests.cs calls it, so those tests check validation that no write goes through. Fix: delete Create and its two assertions, and update the sentence in skills/tw-aggregate-pattern/SKILL.md that says the partial validates inputs in Create. If the factory must stay for the model's shape, say so in its Design region.

## Reviewer summary

Round 1 reviewed da98e343c against the task, its restatement, and RFC 731 Decisions 1 and 2. The restatement matches the task, so there is no misread to record.

The main shape is right:
- Callers pass scope and name only.
- Puts are create-only, and deletes leave zero-length tombstones.
- Old two-segment keys still resolve.
- Reads are bounded to the remaining allowance plus one byte.
- Providers are selected at registration, and the key columns are widened to 162.
- The endpoint tests check the download headers for a text file and a PNG.

Nine findings are open: four bugs, four suggestions and one nit.
- **M1 (most serious):** the new startup check refuses to boot if any attachment row has no bytes. Task 522 records two production rows in exactly that state and deliberately kept them, so this build would stop that host from starting even with no provider change.
- **M2:** the Postgres insert is no longer covered by the retry and lost-reply handling the old store had.
- **M3:** nothing tests the startup refusal, a legacy key on Postgres, or any Azure behavior.
- **M4:** filesystem writes are not flushed to disk before the rename, so a power loss can leave a row without its bytes.
- **M5 to M9:** wrong problem text for scan and name-conflict rejections, an unkeyed store that other slices would pick up, many small Azure block requests, stale docs and skills, and a factory method only tests still use.

I ran no build, test or audit gates. The recorded results cover build, 51 tests, the SmokeNoPostgres template smoke and the audit, and they state that Azure was not exercised live. One targeted read-only command, ilspycmd on EF Core Relational's RelationalDatabaseFacadeExtensions, confirmed for M2 that ExecuteSqlAsync does not go through the retrying execution strategy. I wrote no kitchen files. The review disposition still has to be added to Results once the findings close.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4, M5, M6, M7, M8, M9
