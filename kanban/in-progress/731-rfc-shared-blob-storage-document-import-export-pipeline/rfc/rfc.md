# RFC: Shared blob storage and document import/export

**Status:** decisions resolved and folded in. The rules live in the Design regions under `source/container-apps/web/platform/blobs` and `source/container-apps/web/platform/documents`, in `skills/tw-slice-isolation` and `skills/tw-blazor-css-strategy`, and in `--twe-print-paper` and `--twe-print-ink`. This file is the debate, not the rule.

**Host:** task 731. Locate this file with `find kanban -type f -path '*/731-rfc-shared-blob-storage-document-import-export-pipeline/rfc/rfc.md'` (exactly one match). The column is not part of the reference.
**Date:** 2027-01-01
**Routine:** `tw-rfc-ballot`

## Why this exists

Generated apps need a place to put bytes that is not a product slice, and a way to move tabular data in and out without each feature picking its own library. Feedback already stores attachment bytes, and `TWA0009` stops every other slice from calling that store. The package list has no CSV, Excel, or PDF library, and the SPA has no print stylesheet.

This RFC decides the shared port, the upload path, the libraries, the import contract, and the print surface. It does not ship the Azure, filesystem, or Postgres adapters, and it does not ship the parsers.

## Out of scope

- Legacy binary Office formats (`.xls`, `.doc`) and Word (`.docx`) templates. A reader that happens to understand `.xls` is not a reason to accept those uploads.
- Media transcoding and CDN image transforms.
- An antivirus daemon in baseline Aspire. An optional scan hook may sit in front of the receipt. This RFC names that hook and does not build it.
- A job runner. Task 728 owns durable execution. Over-threshold imports name the receipt they would hand to that runner.
- Choosing a tenant product model. This repo has no tenant aggregate. Isolation is a key prefix the calling slice chooses.

## Evidence matrix

Verified in this worktree on 2027-01-01. Package license rows were read from the NuGet flat container the same day (nuspec `license` element, or `license.txt` inside the nupkg when the nuspec points at a file). Reviewers re-check any row they rely on.

| Claim | Path or source | What is there |
| --- | --- | --- |
| Feedback blob port | `source/container-apps/web/features/feedback/i-feedback-attachment-blob-store-application.cs` | `IFeedbackAttachmentBlobStore` in `TimeWarp.Architecture.Features.Feedback.Application`. `PutAsync` takes `byte[]` and a caller-supplied `contentType`. `OpenReadAsync` returns a caller-owned stream or null. |
| Azure adapter | `source/container-apps/web/features/feedback/azure-feedback-attachment-blob-store-infrastructure.cs` | `Azure.Storage.Blobs`. One private container, created on first use. `ContentType` is the string the caller passed. Missing blobs read as null. Delete is `DeleteIfExists`. |
| Postgres adapter | `source/container-apps/web/features/feedback/ef-feedback-attachment-blob-store-infrastructure.cs` | `bytea` via `FeedbackAttachmentBytes`. `contentType` is discarded. Reads load the whole value (cap 5 MiB) into a `MemoryStream`. Design: upload writes bytes before the row and deletes them if the insert throws; remove deletes the row before the bytes. A gap leaves unreferenced bytes, never a row without bytes. |
| No foreign key from bytes to the row | `source/container-apps/web/features/feedback/feedback-attachment-bytes-domain.cs` | `StorageKey` is the primary key. Design states there is no FK, because the write order would violate one. |
| Mode selection | `source/container-apps/web/features/feedback/feedback-module-infrastructure.cs` | Azure when `FeedbackAttachments:ConnectionString` is set, otherwise the Postgres module replaces the port. No in-memory store. Empty configuration registers `UnavailableFeedbackStorage`. Container name defaults to `feedback-attachments` and must be a private Azure container name. Design rejects Cloudflare R2 as a second object stack. |
| Registration is behind postgres | `source/container-apps/web/projects/web-server/program.cs` | `FeedbackModule.ConfigureServices` and `PostgresDbModule.ConfigureServices` are inside `#if postgres` (lines 212–214 and 218–220). `MailModule` is outside that gate. |
| Azure package is not behind that gate | `source/container-apps/web/projects/web-infrastructure/web-infrastructure.csproj` | `PackageReference Include="Azure.Storage.Blobs"` sits outside the `<!--#if (postgres)-->` block. `Directory.Packages.props` pins `Azure.Storage.Blobs` 12.30.2. No other CSV, Excel, PDF, or S3 package is pinned. |
| Magic-byte check before either store | `source/container-apps/web/features/feedback/feedback-attachment-content-application.cs` | The handler reads the body once, under `MaxBytes`. PNG, JPEG, GIF, WebP, and PDF are matched by signature. `text/plain` rejects a NUL and a prefix that is html, script, or svg. Mismatch is 415. |
| Allow-list, not the request header | `source/container-apps/web/features/feedback/feedback-attachment-rules-contracts.cs` | `CanonicalContentType` returns one of png, jpeg, gif, webp, pdf, text/plain. `MaxBytes` is 5 MiB. `PendingLifetime` is 24 hours. SVG and HTML are refused. |
| Download headers | `source/container-apps/web/features/feedback/download-feedback-attachment/download-feedback-attachment-endpoint-server.cs` and `feedback-attachment-http-application.cs` | Every success sets `X-Content-Type-Options: nosniff` and `Cache-Control: private, no-store`. Images are `inline`. PDF and text are `attachment`. The media type is the allow-list spelling. |
| Key shape today | `source/container-apps/web/features/feedback/feedback-attachment-domain.cs` | `StorageKey` is `{owner:N}/{attachment:N}` with no leading slash. Two segments, not a slice prefix. |
| Expiry deletes the row, then the blob | `source/container-apps/web/features/feedback/upload-feedback-attachment/upload-feedback-attachment-handler-application.cs` | Unlinked files older than `PendingLifetime` are removed before the cap is counted. A blob delete that throws is logged. The row is already gone. The Design region calls that leftover an orphan. |
| No upload receipt | the upload response in that handler | Response is id, file name, content type, size, download path. No digest and no timestamp on the wire. |
| Slice law | `skills/tw-slice-isolation/SKILL.md` | Slice id is the namespace under `{RootNamespace}.Features`. Product A may not reference product B. Product may reference Outside, substrate, and `Features.Applications`. `IFeedbackAttachmentBlobStore` lives in `Features.Feedback`, so another product slice cannot call it without `[CrossSliceReference]`. |
| Server platform code is outside that root | `source/container-apps/web/platform/mail/i-email-sender-application.cs` | Namespace `TimeWarp.Architecture.Mail`, folder `platform/mail`. Not `Features.Applications`. |
| Print CSS | `skills/tw-blazor-css-strategy/SKILL.md`; search of `source/**/*.css` and `source/**/*.razor` | Component CSS is `*.razor.css`. A `<style>` element in a component is forbidden. Tokens are `var(--twe-*)` from `web-spa/wwwroot/css/tokens.css`. No `@media print` rule exists in this tree. |
| Localization is not built | `kanban/to-do/665-build-typed-english-and-thai-localization-for-time-warp-apps/task.md` | Phase 1 asks for language, culture, time zone, and calendar as independent values, and for the same rendering with explicit recipient preferences for email, PDF, reports, and notifications. Phase 3 asks to verify Thai shaping and PDFs in English and Thai. No catalog code in this tree. |
| Preview then apply | `kanban/done/676-research-optional-entra-profile-sync-for-generated-apps/task.md` | A run is two steps. Preview changes nothing. Apply does what the preview showed for the ticked rows. A person who changed between preview and apply is not touched. |
| Ownership RFC does not cascade blobs | `kanban/done/724-rfc-model-driven-ownership-orphan-prevention-and-delete-behavior/rfc/rfc.md` | Resolution: aggregation delete is `Restrict`. Deferrals include "Feedback attachment cascade and `OwnerPrincipalId`". Blob bytes are not an ownership edge in that matrix. |
| Jobs are not built | `kanban/to-do/728-rfc-durable-background-jobs-scheduling-distributed-locks/task.md` | No queue library in `Directory.Packages.props`. |
| The web app is not a Native AOT publish | `source/libraries/timewarp-identity/timewarp-identity.csproj` | Identity records that `IsAotCompatible` stays off. `PublishAot` is set for `tools/dev-cli`, not for the web host. Library choice still refuses reflection-heavy mappers so a later AOT host is not blocked. |
| NuGet licenses, stable versions, 2027-01-01 | NuGet v3 flat container | See the license table in Decision 3. `Azure.Storage.Blobs` 12.30.2 is MIT. `AWSSDK.S3` 4.1.100.3 is Apache-2.0. |

## Objective invariants

These are not balloted. A resolution that breaks one is out of order. Invariant 2 in this list is the narrowed rule. The ballots read the sentence quoted under Invariant 2, corrected. Invariant 3 below is the wording the ballots read. The resolution narrows it.

1. **The client does not choose the media type.** `Content-Type`, the file extension, and the file name are claims. Bytes are stored under a type only when a signature check for that type matches. A type with no signature rule is rejected. `text/plain` is a signature rule (no NUL, and no html, script, or svg prefix), not a free pass.
2. **Untrusted downloads are not executed by the browser.** Every untrusted download sets `Content-Disposition: attachment` and `X-Content-Type-Options: nosniff`. A sniffed type is not an inline grant. Feedback's existing image response is a separate display path: png, jpeg, gif, and webp that already passed Feedback's signature check may be `inline` for `img src`, and that response still sets `nosniff`. PDF, text, CSV, and every other download stay `attachment`. No other feature adds an inline type.
3. **Formula injection is neutralized on the way out.** A CSV or Excel cell whose text begins with `=`, `+`, `-`, `@`, tab, or CR is prefixed with an apostrophe before it is written. Import does not strip that prefix. The source value stays intact in the database.
4. **The license is OSI-permissive, checked on the pinned version.** Accept MIT, Apache-2.0, BSD, and MS-PL. Reject AGPL, a revenue or seat gate, and a source-available community license. The check is the nuspec `license` expression, or the license file inside that version's nupkg. "The project used to be MIT" is not a pin.
5. **`SmokeNoPostgres` still builds.** No new `.template.config/template.json` symbol. Feedback's module registration stays inside `#if postgres`. A memory blob store is never the silent fallback in front of durable attachment rows.
6. **A row that claims bytes has those bytes.** The tolerated leftover is bytes with no row. The forbidden leftover is a row with no bytes. That is the Feedback write order, and it stays. RFC 724's delete matrix does not grow an EF foreign key from the byte row to the attachment: 724 deferred Feedback attachment cascade, and a required FK rejects the current write-bytes-then-row order.
7. **No second job runner and no second localization stack.** Over-threshold work waits for task 728. Culture, calendar, language, and time zone are explicit arguments. Nothing in this pipeline reads `CultureInfo.CurrentCulture` or a Blazor circuit to format a file for a recipient.
8. **Baseline Aspire does not gain ClamAV or a headless browser.**

## Decision 1 — `IBlobStore`, adapters, and retention

### What is wrong today

`IFeedbackAttachmentBlobStore` is the only blob port, and it sits in a product slice. A statements slice, an export slice, or a brand-asset slice cannot call it. The port takes a `byte[]`, so the caller has already buffered the body. There is no digest. R2 was refused inside Feedback because it would be a second SDK that only Feedback used. That reason does not survive a shared port, but it does survive putting `AWSSDK.S3` on the template host.

There is no tenant type. Feedback's key is `{owner}/{attachment}`. Another slice that copied that shape could collide inside one container.

### Options

- **A. `platform/blobs`, namespace `TimeWarp.Architecture.Blobs`, outside `Features`.** Same placement as `platform/mail`. Every product slice may call it. The port takes a `Stream` and returns a receipt. Adapters: Azure (the SDK already referenced), filesystem when an operator sets a root, Postgres `bytea` when postgres is on and neither Azure nor a filesystem root is set, and an explicit memory provider for tests and `SmokeNoPostgres`. `AWSSDK.S3` lives in an optional package the template host does not reference.
- **B. Put the port in `Features.Applications`.** The skill's platform tier. Product slices may call it. It mixes a byte store into the SPA application-state slice, and the server platform code does not use that namespace.
- **C. One store per feature, shared by copying.** Feedback's design stays local. The next slice copies the Azure and `bytea` code. `TWA0009` stays green because nothing calls across. The template grows a second private container and a second `bytea` table per feature.

### Author lean

**A.**

`BlobObjectKey` is three segments, `{slice}/{scope}/{name}`: a slice token, a scope the slice chooses (Feedback keeps the owner id as the scope), and an opaque name. No leading slash, no backslash, no `.` or `..` segment, no control character. The store refuses a key whose slice segment is not the slice that asked. Callers do not pass another slice's key.

`PutAsync` accepts a stream, a claimed type, a max length, and a signature predicate. It returns a `BlobReceipt`: verified content type, byte length, lowercase SHA-256 hex, the key, and the write timestamp. `OpenReadAsync`, `ExistsAsync`, and `DeleteAsync` stay on the port. The memory implementation lands with the types. Azure, filesystem, and `bytea` are a child. Feedback's two adapters move in that child. Existing `{owner}/{attachment}` keys keep working behind Feedback's own mapping until that child reads them. New writes use the three-segment key.

Provider selection, in order, when the host asks for the default:

1. Azure when `BlobStore:ConnectionString` is set (Feedback's setting moves with the adapter).
2. Filesystem when `BlobStore:Root` is set. Opt-in. A restart keeps the files. It is not the default, because a database backup would then omit the bytes.
3. Postgres `bytea` when the postgres flag is on and neither of those is set. Same restart story Feedback has now.
4. Memory only when `BlobStore:Provider` is `Memory`. A host that also registers durable attachment rows refuses to start. `SmokeNoPostgres` has no Feedback module, so it never hits that refusal. Tests use this provider.
5. Otherwise the port is the unavailable store: reads miss, writes throw. That is today's `UnavailableFeedbackStorage`.

Retention is metadata on the receipt and on the object (`WrittenAt`), not an EF cascade. The feature that owns the row deletes the blob in the same order Feedback uses now. Unlinked objects older than the feature's pending lifetime are deleted by that feature. A sweeper across slices waits for task 728. RFC 724 is honored by not inventing a blob ownership edge.

S3 and Cloudflare R2 are one optional package, `AWSSDK.S3` inside that package, service URL and path-style set by configuration. The template host does not reference the package. A hand-rolled SigV4 client is rejected: a wrong canonical request is a security bug, and S3 is not a bearer-token HTTP API. The package is specified here and not filed as a child until a deployment needs it.

No new template symbol. `Azure.Storage.Blobs` stays a direct reference of `web-infrastructure` because the Azure adapter compiles there. It is already on that project for `SmokeNoPostgres` today.

## Decision 2 — Proxied streaming, presigned upload, and receipts

### What the two paths actually guarantee

A proxied put can sniff, hash, and enforce the cap before anything durable is visible under the caller's key. The receipt and the bytes appear together.

A presigned or SAS put lets the browser talk to the object store. The server has not seen the bytes. Magic-byte and hash checks happen later, in a quarantine prefix, and the receipt exists only after a promotion copy. Filesystem and Postgres have no presign. Those adapters would still be proxied, so the port would grow two write protocols. A client that races the promotion can observe an object the server has not accepted, unless the final key is unreadable until promotion. That is a second ACL story Azure and S3 do not share.

Feedback already buffers up to 5 MiB because the `bytea` adapter materializes the value. Streaming the Azure write does not remove that buffer for the Postgres adapter. It does remove the extra `byte[]` copy on the Azure path once the child streams.

### Options

- **A. One proxied write.** The server reads the stream up to the cap, sniffs, hashes, then writes. The receipt is the result of that write. No presign API on the port.
- **B. Presigned upload as the default, quarantine, then promote.** Fewer bytes through the app for large objects. The receipt is delayed. Postgres and filesystem cannot do it. The synchronous sniff invariant becomes a workflow.
- **C. Proxied by default, presign as an adapter extra for object stores above a size.** Two protocols. The receipt rule is the same as B for the large path.

### Author lean

**A.** The port has no presign method. A later object-store adapter may offer one beside the port. It does not return a `BlobReceipt` until the server has sniffed and hashed, which means the object is still quarantined and the receipt path is still a server read. That is A with a slower network, so it is not worth a second contract until a measured upload needs it.

The receipt is a sealed record:

- `ContentType` — the type the signature accepted, not the request header
- `Length` — bytes written, greater than zero, at most the policy cap
- `Sha256Hex` — 64 lowercase hex characters, SHA-256 of those bytes
- `Key` — the `BlobObjectKey`
- `WrittenAt` — UTC timestamp the store recorded

Empty, over-cap, and signature mismatch do not write and do not return a receipt. The feature maps those to its own 400, 413, and 415 the way Feedback does.

The optional scan hook is a predicate the host may register. The store calls it after the signature matches and before it writes the caller's key. No scanner ships in the template. A missing scanner is not a failure.

## Decision 3 — CSV, Excel, and PDF libraries

Versions and licenses below are the stable NuGet versions inspected on 2027-01-01. A child re-checks the pinned version before the `PackageReference` lands. This tree's web host is not Native AOT. The bar is still "no reflection mapper and no license surprise", not "we published an AOT binary in this RFC".

| Package | Stable inspected | License on that version | Role it is fit for | Why it loses or wins |
| --- | --- | --- | --- | --- |
| Sep | 0.19.0 | MIT (nuspec expression) | CSV read and write | Documents trimming and Native AOT. No object mapper, which keeps formula neutralization and culture in our code. |
| Sylvan.Data.Csv | 1.4.4 | MIT (`license.txt` in the nupkg) | CSV via `DbDataReader` | Permissive and streaming. Weaker published AOT story than Sep. A second CSV stack. |
| CsvHelper | 34.1.0 | `MS-PL OR Apache-2.0` | CSV with class maps | Permissive, not revenue-gated. Maps types by reflection. Higher allocations. The class map hides the neutralization step. |
| SpreadCheetah | 1.29.0 | MIT | Write `.xlsx` only | Forward-only, low allocation, documents trimming and Native AOT, source-generated cell writers, styles and column width. Cannot read. |
| Sylvan.Data.Excel | 0.5.8 | MIT (`license.txt` in the nupkg) | Read `.xlsx` (also `.xls` and `.xlsb`) and write a new unstyled sheet | No external dependencies. Readme: forward-only reader, writer cannot edit or format. Author has said the library does not use reflection. No `IsAotCompatible` claim was in the nupkg. |
| ExcelDataReader | 3.9.0 (4.0.0 is a beta) | MIT | Read, including legacy `.xls` | `IExcelDataReader` can stream. `AsDataSet` materializes the sheet. The repository has touched `IsAotCompatible`. We do not need a third reader, and we do not import `.xls`. |
| MiniExcel | 2.0.1 (later 2.0.3 is a preview) | Apache-2.0 | Read and write, streaming rows | Permissive and row-streaming. `Query<T>` and `dynamic` / `ExpandoObject` are the documented mapping path. That is the reflection and trim hazard. |
| ClosedXML | 0.105.1 | MIT | In-memory workbook | Permissive. Loads the workbook to edit it. The wrong shape for an export of many rows. |
| DocumentFormat.OpenXml | 3.5.1 | MIT | Raw Open XML | Permissive. A feature author should not hand-build a package of XML parts. |
| QuestPDF | 2026.9.2 | `LICENSE.md` in the nupkg, Community License 3.0 | PDF layout | The project states this is not an OSI license. Eligibility stops at a revenue threshold and excludes public companies and public-sector bodies. Out. |
| PDFsharp | 6.2.4 MIT; 6.5.0 and 6.5.1 `AGPL-3.0-only`; 7.0.0 previews AGPL | the expression on that version | PDF layout | The maintained line is AGPL. Pinning 6.2.4 to keep MIT freezes the generator on a line the publisher left. Complex-script shaping is not this library's job. |
| iText 9 / iTextSharp | 9.8.0 / 5.5.13.7 | AGPL | PDF | Out. |
| PdfPig | 0.1.16 | Apache-2.0 | Read PDF text | A reader, not a report writer. |

### Options

- **A. Sep, SpreadCheetah, and Sylvan.Data.Excel. No PDF library.** CSV through Sep. `.xlsx` write through SpreadCheetah. `.xlsx` read through Sylvan.Data.Excel, after a ZIP signature check, so the OLE compound signature of legacy `.xls` never reaches the reader. PDF bytes are the browser's print-to-PDF of the print stylesheet in Decision 5.
- **B. Sylvan only: `Sylvan.Data.Csv` and `Sylvan.Data.Excel`.** One author, `DbDataReader` end to end, unstyled `.xlsx` write. Fewer packages. The write path cannot express a header style. The AOT claim is "no reflection", not a documented Native AOT publish.
- **C. MiniExcel or ClosedXML or Open XML as the feature API, plus QuestPDF or current PDFsharp.** One package does more. It also takes a reflection mapper, a DOM workbook, or a license the invariant rejects. A native PDF layout still does not shape Thai the way the browser does.

### Author lean

**A.** The import code maps columns itself, neutralizes formula text itself, and formats dates from the explicit culture. That is the code Sep forces into the open. SpreadCheetah is the writer because an export is allowed to set a header row and column widths without taking ClosedXML's DOM. Sylvan.Data.Excel is the reader because it streams and its writer is not used, which avoids two writers. ExcelDataReader is not added.

No PDF package is pinned. QuestPDF's current license fails invariant 4. PDFsharp's current stable license fails it too. A headless browser is invariant 8. Task 665's PDF check is the print stylesheet, printed from the browser, in English and in Thai.

## Decision 4 — Streaming ingestion, preview, and background handoff

### What 676 already requires

Preview changes nothing. Apply does the preview, for the rows the operator left ticked. If the source changed, the changed row is not applied. An import that writes on the first request cannot meet that.

A CSV or workbook can be larger than the 5 MiB Feedback buffers on purpose. Hashing still requires one full read. Holding every parsed row in a list does not.

### Options

- **A. One forward pass, then an explicit apply.** The parser yields rows with `IAsyncEnumerable`. The preview pass hashes the bytes, checks each row, and keeps a bounded diagnostic list (the first 100, plus a total count). It writes nothing. Apply sends the receipt digest and the tick set. The server re-reads the stored blob, and if the digest differs it applies nothing. Under 5 MiB and 10,000 data rows the two calls run on the request. Over either threshold the bytes are stored with `IBlobStore` and the request is refused until task 728 can run the same two phases on a worker.
- **B. Bounded batches on one request.** The handler parses, validates, and writes in chunks of a few hundred rows. Simpler. There is no preview, and a failure mid-batch has already committed.
- **C. Every import is a background job.** Even a 20-row file waits on a runner this repo does not have.

### Author lean

**A.** The thresholds are `FeedbackAttachmentRules.MaxBytes` (5 MiB) and 10,000 data rows, counted on the preview pass without retaining the rows. Either one trips the job path. The diagnostic cap is 100 retained problems. The digest is the SHA-256 receipt from Decision 2 when the file was stored, or the hash of the request body when it stayed on the request.

Until task 728 lands a worker, over-threshold preview returns a problem and does not start a queue. Under-threshold behavior does not depend on 728.

Apply without a matching preview digest is a client bug and writes nothing. Unticked rows write nothing. That is 676's rule, including the "changed between preview and apply" case: a different digest means the whole apply is stale, because this file is one object, not one directory person.

## Decision 5 — Print layout and localization

### What the SPA can do today

Component CSS is isolated `*.razor.css`, linked from `<head>` before first paint. A `<style>` element is forbidden because prerender encodes it. Colors come from `--twe-*` tokens. Nothing in the tree is a print sheet. A PDF library would be a second layout system, and the engines that are still permissively licensed do not do Thai shaping. The browser does, when the font covers the script.

Task 665's phase 1 formats with explicit language, culture, time zone, and calendar, and names PDF and reports as consumers. Those four values are the same four the mail RFC calls `RecipientPreferences`. This task does not add a second preferences type and does not move mail's.

### Options

- **A. Print components in the SPA, `@media print` in their isolated CSS, tokens for paper and ink.** A report page composes sheet, section, and table components. Print rules live in `*.razor.css`. New tokens `--twe-print-paper` and `--twe-print-ink` live in `tokens.css` with the other role tokens, including the dark-theme block. CSV, Excel, and the print page take an explicit culture, calendar, language, and time zone. They do not read `CurrentCulture`. Server-side PDF is not a library.
- **B. One global `print.css` linked from the shell.** Easy to find. It becomes the dumping ground the CSS skill already rejects, and it cannot travel with a feature that owns the report.
- **C. A native PDF document model as the report.** One renderer for download and for paper. It duplicates the Blazor report and fails the license invariant or the Thai-shaping requirement.

### Author lean

**A.** The components are a child. This task records the CSS rule in `tw-blazor-css-strategy` so that child does not invent a `<style>` block. The font stack names a Thai-capable face and does not embed a commercial font. English and Thai are the two languages task 665 already named. A missing translation is that task's build diagnostic, not a fallback string invented here.

Excel and CSV format numbers and dates with the explicit culture. The separator and the formula-neutralization step stay in our writer, not in `CurrentCulture`.

## Reviewer opinions

Reviewers append a ballot under this heading. The matrix above stays as written. A reviewer who shows a row is false gets a correction in the tally notes, not a silent edit of their ballot.

The first grok consult (profile `advisor-grok`, model grok-4.7, effort high) hit its turn limit while reading the slice skill and RFC 724. Log task `30bf2a91-64e5-4d14-8f66-c5d449fded10`. It returned no ballot. The retry below is the ballot that counts. Codex session `01a2d123-4823-7953-b8f0-bb5ac159078e`, model `gpt-6.3-astra` (the ballot names itself GPT-6), harness codex. Claude session was not printed. The grok retry session was not printed.

### GPT-6 — 2027-01-01
**Overall:** Approve A across all five decisions, with explicit CSV escaping, workbook validation, and preview integrity requirements.

**Decision 1 (blob port and adapters):** A — Shared platform placement preserves slice isolation. Require create-only writes or immutable object versions so replacement cannot invalidate an existing receipt.

**Decision 2 (proxied upload and receipts):** A — One validation contract works across providers. Specify bounded temporary staging for non-seekable streams when scanning requires replay.

**Decision 3 (CSV, Excel, PDF):** A — Rechecked all four proposed CSV/Excel packages at the stated versions. All are MIT. [Sep](https://www.nuget.org/packages/Sep/0.19.0) wins narrowly on documented AOT compatibility. [Sylvan.Data.Csv](https://www.nuget.org/packages/Sylvan.Data.Csv/1.4.4) remains credible, and either supports explicit neutralization. Require Sep `Escape=true` and `Unescape=true`. [Sylvan.Data.Excel](https://www.nuget.org/packages/Sylvan.Data.Excel/0.5.8) alone suffices for plain exports. Styled headers and column widths justify [SpreadCheetah](https://www.nuget.org/packages/SpreadCheetah/1.29.0). Reject [QuestPDF](https://www.questpdf.com/pricing.html) on eligibility restrictions and [PDFsharp 6.5.1](https://packages.nuget.org/packages/PDFsharp/6.5.1) on AGPL-3.0-only. Confirmed 6.2.4 remains MIT. Browser printing removes the need to freeze that dependency.

**Decision 4 (preview and handoff):** A — Specify how small uploads survive between requests. Bind preview to actor, digest, mapping and destination concurrency versions. An unchanged file cannot establish unchanged destination rows.

**Decision 5 (print and locale):** A — Verify actual English and Thai print output, including font availability and pagination. Preserve typed numeric Excel cells.

**Anything the author missed:** ZIP magic cannot establish XLSX identity. Validate OOXML workbook content types, reject macro-enabled and binary workbooks, and bound expanded bytes, entry counts and shared strings. Test quoted delimiters, embedded newlines and formula prefixes together.

### Claude Opus 5.6 — 2027-01-01

Adversarial review. Profile `advisor-claude`, model `claude-opus-5-6`, effort high.

**Overall:** A on all five. Decisions 1–4 need amendments. NuGet rows not re-verified (network denied).

**Decision 1 (blob port and adapters):** A, amended — The store cannot refuse another slice's key, because nothing tells it who is asking. Inject a slice-bound handle that adds the prefix. `feedback-attachment-bytes-model.cs` caps keys at 80; two GUIDs plus separators leave 14 characters for the slice. Changing provider strands existing bytes, breaking invariant 6; require migration or refuse startup.

**Decision 2 (proxied upload and receipts):** A, amended — Cap, hash and the whole-body NUL check finish only at EOF, so "check, then write" means buffering. Third option: staged write, commit after verification (Azure uncommitted blocks, filesystem temp-and-rename, buffered `bytea`).

**Decision 3 (CSV, Excel, PDF):** A for CSV/Excel; PDF incomplete — Task 665 line 14 wants PDF rendered "independently of Blazor"; the matrix omits those words. Browser printing cannot produce unattended statements. Defer server PDF explicitly, as an optional package like S3. A ZIP signature also admits `.xlsb` and `.docx`; check workbook parts and cap decompressed size.

**Decision 4 (preview and handoff):** A, amended — 676 rechecks "the directory or the accounts"; a file digest covers only the source. Recheck target rows too. Clients can compute the digest, so it doesn't prove a preview ran; use a signed, expiring token bound to principal and digest. Don't store over-threshold files while refusing them: that creates ownerless blobs. Under-threshold apply must re-upload, since no blob exists to re-read.

**Decision 5 (print and locale):** A — I tried to break it on app chrome: a report's isolated CSS cannot hide `TimeWarpPage`. Fixable with print rules in the shell's own CSS or a shell-less route. `@page` isn't scoped; use named pages.

**Anything the author missed:** Invariant 3 corrupts data: `+66…` exports as `'+66…'`, then reimports with the apostrophe. In `.xlsx`, string cells aren't formulas, so the apostrophe is visible. Limit it to CSV text fields and define round-tripping. Invariant 1 needs a CSV rule, or CSV uploads are rejected.

### grok-4.7 — 2027-01-01

Retry after the failed consult above. Profile `advisor-grok`, model grok-4.7, effort high. The prompt told this pass not to use tools.

**Overall:** A on all five. Each A closes a failure the other options leave open. Fold the constraints below into the resolution before any child writes an adapter or a parser.
**Decision 1 (blob port and adapters):** A — Failure checked: a memory store silently fronting durable attachment rows, and a second slice reusing Feedback's two-segment key in one container. `TimeWarp.Architecture.Blobs` matches `platform/mail`. Memory stays explicit, and any host that registers durable blob-metadata rows refuses it, not only Feedback. If both a connection string and a filesystem root are set, fail closed. Keep reading `FeedbackAttachments:ConnectionString` until the child migrates it. The slice segment stops accidental collisions; the caller supplies that token, so it is not a security boundary.
**Decision 2 (proxied upload and receipts):** A — Failure checked: bytes visible under the caller's key before sniff and hash, including a promotion race Azure and S3 do not ACL the same way. One proxied write, no presign on the port. Hash while streaming and drop the tail past the cap. A registered scan hook that throws fails closed. A missing hook is success.
**Decision 3 (CSV, Excel, PDF):** A — Failure checked: a reflection mapper hiding formula neutralization, or a PDF pin that is not OSI-permissive (QuestPDF Community, current PDFsharp AGPL). Sep, SpreadCheetah, and Sylvan.Data.Excel after a ZIP signature; do not use Sylvan's writer. Cap ZIP entry count and uncompressed size. Legacy `.xls` stays rejected.
**Decision 4 (preview and handoff):** A — Failure checked: apply writing rows the preview did not show, or writing a file whose bytes changed. Digest mismatch applies nothing. The ticked set is one transaction. Over 5 MiB or 10,000 data rows, return a problem and do not store bytes unless a pending row exists for this feature's lifetime sweep.
**Decision 5 (print and locale):** A — Failure checked: a global print sheet, or a native PDF engine that misses Thai shaping and the license rule. `@media print` stays in `*.razor.css`. `--twe-print-paper` and `--twe-print-ink` stay paper and ink in both theme blocks. The CSV separator is an explicit argument. Emailed PDF bytes are a non-goal relative to task 665.
**Anything the author missed:** Generalize the Memory refusal past Feedback. Fail closed when two providers are configured. Honor the old Feedback connection string. Stream to the cap. Do not orphan an over-threshold blob with no sweepable row. Make apply atomic. Cap ZIP expansion. Pin print tokens against the dark theme. State that a server-rendered or mailed PDF is outside this pipeline. The slice token is a collision guard a caller can still forge.

## Tally

No letter dissent. Every reviewer voted A. The amendments are binding where the resolution accepts them. Claims re-checked on 2027-01-01:

- `feedback-attachment-bytes-model.cs` sets `StorageKey` `MaxLength` 80. Two N-format GUIDs and one slash are 65 characters. A `feedback/` prefix does not fit a 15-character slice token in that column. The platform key is not that column.
- Task 665 line 14 asks to render email, PDF, reports, and notifications with explicit recipient preferences independently of Blazor. Browser print does not meet the PDF half of that sentence. This RFC does not claim it does.
- Sep 0.19.0 documents `SepWriterOptions.Escape` and `SepReaderOptions.Unescape`. Both default to false (checked on the v0.19.0 README). The child must set both.
- Codex rechecked Sep 0.19.0, Sylvan.Data.Csv 1.4.4, Sylvan.Data.Excel 0.5.8, and SpreadCheetah 1.29.0 as MIT, and PDFsharp 6.5.1 as AGPL-3.0-only with 6.2.4 still MIT. That matches the license table. Claude did not re-check NuGet (network denied) and is not a source for those rows.
- A caller-supplied slice token is not a security boundary. The store is constructed for one slice and prefixes scope and name itself.

| # | Topic | GPT-6 | Claude Opus 5.6 | grok-4.7 | Status |
| --- | --- | --- | --- | --- | --- |
| 1 | Blob port and adapters | A | A, amended | A | resolved 2027-01-01: A, refined |
| 2 | Proxied upload and receipts | A | A, amended | A | resolved 2027-01-01: A, refined |
| 3 | CSV, Excel, PDF | A | A for CSV/Excel; PDF deferred | A | resolved 2027-01-01: A, PDF deferred |
| 4 | Preview and handoff | A | A, amended | A | resolved 2027-01-01: A, refined |
| 5 | Print and locale | A | A | A | resolved 2027-01-01: A, refined |

## Resolution

Maintainer resolution. Letter A stands on all five. The amendments below are the refinements, not a third-option flip, except where a reviewer named a staging write or a deferred PDF package. Staging stays inside the one proxied contract. The PDF package stays unbuilt.

### Invariant 2, corrected

The ballots read: `Content-Disposition` is `attachment` unless the feature's allow-list marks that verified type as inline. That sentence is withdrawn. Untrusted downloads set `Content-Disposition: attachment` and `X-Content-Type-Options: nosniff`. Sniffing a type does not make it inline. The only inline response is Feedback's existing verified image path (png, jpeg, gif, webp) for `img src`, and that response still sets `nosniff`. PDF, text, CSV, and every other download are `attachment`. No other feature adds an inline type. Child 731-001 carries response-header tests for an untrusted download and for that image path.

### Invariant 3, corrected

CSV text is the only place an apostrophe prefix is written. A cell is prefixed when it begins with `=`, `@`, tab, or CR, and when it begins with `+` or `-` only if the remainder is not an ASCII number (digits, at most one dot). `+6681` and `-12.5` stay. `+66 81` is prefixed because of the space. Restore strips one leading apostrophe only when the remainder would have been prefixed. A value that was already an apostrophe plus a dangerous tail is ambiguous with that round trip. Excel writes untrusted text as strings, never as formulas, and does not add the apostrophe. `CsvFormula` only writes that prefix. It does not inspect bytes. `text/csv` uses the same plain-text signature rule as `text/plain`: no NUL, and no html, script, or svg prefix. The import child supplies that byte-level policy and rejects the object before storage. Rejection tests cover a NUL and an html, script, or svg prefix. The tests on this task cover the phone, the number, and the formula.

### Decision 1 — A, refined

`IBlobStore` lives in `source/container-apps/web/platform/blobs`, namespace `TimeWarp.Architecture.Blobs`, outside `Features`. `skills/tw-slice-isolation` says a shared host port is that placement, and that a product slice does not call `IFeedbackAttachmentBlobStore`.

The store is constructed for one slice. `BlobName` is scope and name only. The store prefixes `{slice}/{scope}/{name}`. Each segment is lowercase `a-z`, `0-9`, and hyphen, with no leading or trailing hyphen. Slice is at most 32 characters. Scope and name are at most 64. The caller cannot pass another slice's key.

Put is create-only. A second put of the same name returns `AlreadyExists` and leaves the first bytes. Delete removes the bytes and retires the name. A later put returns `AlreadyExists` and stores nothing, so a receipt never names a different body. Azure, filesystem, and Postgres adapters keep that retirement. `MemoryBlobStore` is that behavior. The memory provider buffers at most 32 MiB. It is an explicit provider. A host that registers durable blob-metadata rows refuses Memory, not only Feedback. Two configured providers fail closed. A provider switch while objects exist refuses startup until a copy migration has run. Until the Feedback child migrates, that host keeps reading `FeedbackAttachments:ConnectionString`.

The shared key is not the Feedback `StorageKey` column (`MaxLength` 80). Existing `{owner:N}/{attachment:N}` keys stay until that child reads them. The child widens the column or uses a new one.

Azure, filesystem, and Postgres `bytea` are a child. No new template symbol. `AWSSDK.S3` stays an optional package the template host does not reference, and it is not a child until a deployment needs it. A hand-rolled SigV4 client is rejected. Retention is receipt metadata plus the feature's own expiry. Blob bytes do not gain an EF foreign key. A sweeper across slices waits for task 728.

### Decision 2 — A, refined

One proxied write. The port has no presign method. The adapter may stage internally: Azure uncommitted blocks, a filesystem temp file renamed into place, or a buffered `bytea` row. The caller's key is not readable until sniff, hash, and the optional scan have passed. Empty, over-cap, and signature mismatch write nothing. Each read asks for the remaining allowance plus one byte, then drops the tail. It does not fill a larger buffer past that allowance. A default `BlobName` is rejected before a key is built.

A null scanner is success. A scanner that returns false is `ScanRejected`. A scanner that throws is `ScanFailed`, except `OperationCanceledException`, which propagates. No antivirus daemon ships.

The receipt is `BlobReceipt`: storage key, the content type the signature accepted, length, lowercase SHA-256 hex, and the store clock's `WrittenAt`.

### Decision 3 — A, PDF deferred

CSV is Sep. The child sets `SepWriterOptions.Escape` and `SepReaderOptions.Unescape` to true. Excel write is SpreadCheetah. Excel read is Sylvan.Data.Excel, and that library's writer is not used. Open a workbook only after the ZIP signature and after `[Content_Types].xml` and `xl/workbook.xml` are present. Reject `word/` and `xl/vbaProject.bin`. Reject `.xlsb`. Cap entry count, uncompressed size, and shared strings. Typed numeric cells stay numbers. No `PackageReference` for these libraries is added on this task.

No PDF library is pinned. QuestPDF's community license and current PDFsharp (AGPL from 6.5.0) fail invariant 4. Unattended, server, and emailed PDF, which is the "independently of Blazor" half of task 665 line 14, is deferred the same way S3 is deferred. Browser print does not close that bullet. A headless browser stays out of baseline Aspire.

### Decision 4 — A, refined

One `IAsyncEnumerable` pass. Preview writes no destination rows. Diagnostics keep the first 100 problems and a total count.

Under 5 MiB and 10,000 data rows, preview stores a pending blob the feature can sweep, and returns `ImportPreviewToken`. The token is an HMAC-SHA256 over the actor, the 64-character lowercase digest, the feature's mapping string, and the expiry. The key is at least 32 bytes. Actor and mapping reject CR and LF. Destination concurrency versions go in the mapping string. Apply reads that pending object and commits the ticked set in one transaction. A file digest does not cover database rows; the mapping string is where the feature puts those versions.

Over either threshold, and while task 728 has no worker, the request returns a problem and stores nothing. Do not store a blob the feature cannot sweep.

`ImportPreviewToken` is the fold-in. The pending-blob preview and the apply transaction are the import child.

### Decision 5 — A, refined

A report route uses the empty layout (`tw-blazor-layout`), so the shell is not on the page. Print rules live in the report component's `*.razor.css` inside `@media print`. `@page` is named, because it is not isolated. `--twe-print-paper` is `#ffffff` and `--twe-print-ink` is `#1a1d28`, in both the light block and `body[data-theme="dark"]`. No `<style>` element. No global `print.css`. `skills/tw-blazor-css-strategy` records that.

CSV separator, culture, calendar, language, and time zone are explicit arguments. Nothing in this pipeline reads `CultureInfo.CurrentCulture`. Do not add a second `RecipientPreferences` type. Task 726 already named those four fields. The report components, including an English and Thai print check for fonts and pagination, are a child.

### What this task lands, and what it defers

Landed here: the port types, the memory store, `CsvFormula`, `ImportPreviewToken`, the print tokens, and the two skill rows. Tests: `memory-blob-store-tests.cs` and `document-import-tests.cs`.

Children, each with `Lands-with: 731`:

- Move feedback attachments onto the shared blob store.
- Add CSV and Excel import and export.
- Add the print-sheet report layout.

Deferred, and not filed: the S3 package, presigned uploads, an antivirus implementation, a native or unattended or emailed PDF, a headless browser, a job runner (task 728), and a second recipient-preferences type.
