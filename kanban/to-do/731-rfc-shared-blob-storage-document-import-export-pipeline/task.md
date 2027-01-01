# RFC: Shared Blob Storage & Document Import/Export Pipeline

## Description

Production applications built on `timewarp-architecture` routinely require slice-independent binary object storage (attachments, statements, exports, brand assets) alongside structured tabular and document import/export (CSV, Excel `.xlsx`, PDF, and printable `@media print` layouts).

Today `timewarp-architecture` confines blob storage inside `Features.Feedback` (where `TWA0009` slice isolation forbids other slices from referencing it) and includes zero document import/export packages:

- **Feedback-scoped blob storage:** `source/container-apps/web/features/feedback/i-feedback-attachment-blob-store-application.cs` (`IFeedbackAttachmentBlobStore`), `azure-feedback-attachment-blob-store-infrastructure.cs` (`Azure.Storage.Blobs` in `Directory.Packages.props`), `ef-feedback-attachment-blob-store-infrastructure.cs` (PostgreSQL `bytea` fallback via `feedback-attachment-bytes-domain.cs`), and `feedback-module-infrastructure.cs`.
- **Document import/export:** `Directory.Packages.props` pins **zero** CSV, Excel (`.xlsx`), or PDF libraries, and `web-spa` has no shared `@media print` report-sheet primitives.

This RFC designs from first principles two composable platform capabilities:

1. **Shared `IBlobStore` platform port (`platform/blobs` or `platform/storage`):** Available to any feature slice without violating `TWA0009` (migrating `Features.Feedback` onto it), supporting Azure Blob Storage, S3-compatible object stores (AWS S3 / Cloudflare R2), local filesystem development storage, and PostgreSQL `bytea` / in-memory fallbacks, with magic-byte MIME verification and cryptographic upload receipts.
2. **Document Import/Export & Print Pipeline:** Low-allocation `.NET 11` CSV and Excel (`.xlsx`) import/export, PDF generation, and `@media print` report layout primitives in `web-spa`, vetted for permissive open-source licensing, memory safety, and localization compatibility.

## Propagation

likely

## Open decisions for RFC ballot

Resolve the following numbered architectural decisions in `rfc/rfc.md` using `tw-rfc-ballot` (`ganda task work 731 --routine rfc`):

1. **Decision 1 — `IBlobStore` platform abstraction, provider adapters, and lifecycle/retention model:**
   - Define the platform port under `source/container-apps/web/platform/` (streaming read/write/delete, logical namespace/prefix isolation per slice and tenant, retention metadata, and orphan-blob prevention/cleanup aligned with settled RFC `724`).
   - Evaluate adapter dependencies for Azure Blob Storage (`Azure.Storage.Blobs`), S3 / Cloudflare R2 (lean AWS SigV4 `HttpClient` vs `AWSSDK.S3`), local filesystem, Postgres `bytea`, and `SmokeNoPostgres` in-memory storage, plus migrating `IFeedbackAttachmentBlobStore`.
2. **Decision 2 — Proxied streaming vs presigned/SAS direct upload, magic-byte MIME validation, and upload receipts:**
   - Compare server-proxied streaming uploads (enforcing synchronous magic-byte file-signature inspection, SHA-256 digest computation, and size limits) against presigned/SAS direct-to-object-store uploads with quarantine-and-verify promotion, and define the verifiable upload receipt model (verified content type, byte length, SHA-256 digest, storage key, timestamp).
3. **Decision 3 — `.NET 11` library choices for CSV, Excel (`.xlsx`), and PDF (licensing, AOT/trimming, and allocations):**
   - Evaluate candidates strictly on permissive OSS licensing (avoiding restrictive or revenue-gated commercial licenses), `.NET 11` trimming/AOT friendliness, and streaming memory profile:
     - **CSV:** `Sep` / `Sylvan.Data.Csv` vs `CsvHelper`.
     - **Excel (`.xlsx`):** `SpreadCheetah` + `ExcelDataReader` / `Sylvan.Data.Excel` vs `MiniExcel` / `ClosedXML` / `DocumentFormat.OpenXml`.
     - **PDF:** Permissive native C# PDF engines vs browser/headless `@media print` HTML rendering.
4. **Decision 4 — Streaming ingestion, dry-run validation preview, and background-job handoff:**
   - Compare `IAsyncEnumerable<T>` row-streaming ingestion with a two-phase preview-then-apply validation contract (returning structured row-level diagnostics before committing writes, consistent with task `676`'s preview/apply discipline) vs bounded batch parsing, and define thresholds for asynchronous Background Job execution.
5. **Decision 5 — `@media print` report layout primitives and localization (`665`) integration:**
   - Define reusable Blazor print-layout components and CSS isolation / `--twe-*` print token rules (`tw-blazor-css-strategy`, zero `<style>` elements in components) and ensure CSV/Excel/PDF outputs honor explicit recipient locale, calendar, and script shaping (including English and Thai under task `665`).

## Requirements

- Author `rfc/rfc.md` under this task folder following `tw-rfc-ballot` (`ganda task work 731 --routine rfc`):
  - Ground an evidence matrix in `source/container-apps/web/features/feedback/*blob*`, `Directory.Packages.props`, `skills/tw-slice-isolation/`, `skills/tw-blazor-css-strategy/`, and task `665`.
  - Separate objective security and licensing invariants (never trust client `Content-Type` or extension without magic-byte sniffing; `Content-Disposition: attachment` + `X-Content-Type-Options: nosniff` on untrusted downloads; CSV formula-injection neutralization; permissive NuGet license verification) from Decisions 1–5.
  - Present first-principles options, trade-offs, and an author lean for each decision.
  - Collect independent ballots from different models, including one adversarial review. Record each model and session under `## Reviewer opinions`, re-verify falsifiable package license/AOT/API claims, and complete the tally table.
- Fold accepted decisions into authoritative artifacts on this host task (Design regions, skill/ADR guidance, or foundational contracts as appropriate, plus child implementation tasks created via `ganda kanban reserve --parent 731 --title "..."` with `Lands-with: 731` for multi-slice implementation — never a separate "Apply RFC resolutions" task).
- Record ballot outcomes, child task breakdown / deferrals, and validation steps in `work.md` (`## Results`).

## Out of scope

- Legacy binary Office formats (`.xls`, `.doc`) and Word (`.docx`) authoring templates.
- Media transcoding or CDN dynamic image transformation pipelines.
- Bundling an external antivirus daemon into baseline Aspire (an optional async scan hook on `IBlobStore` may be specified as an extension seam).

## Checklist

- [ ] Verify evidence matrix in `rfc/rfc.md` against `features/feedback/*blob*`, `Directory.Packages.props`, `TWA0009` slice-isolation rules, and candidate `.NET 11` package licenses
- [ ] Separate objective security/licensing invariants from numbered Decisions 1–5 with first-principles options, trade-offs, and author leans in `rfc/rfc.md`
- [ ] Collect independent multi-reviewer ballots (including adversarial review) in `rfc/rfc.md` and re-verify falsifiable library and repo claims
- [ ] Complete tally table and resolve any dissent in `rfc/rfc.md`
- [ ] Fold accepted decisions into authoritative artifacts on this task and reserve child implementation tasks (`ganda kanban reserve --parent 731 --title "..."`) where implementation spans multiple slices
- [ ] Record summary, child task breakdown / deferrals, and validation commands in `work.md` (`## Results`)

## Notes

- Existing Feedback blob implementation: `source/container-apps/web/features/feedback/i-feedback-attachment-blob-store-application.cs`, `azure-feedback-attachment-blob-store-infrastructure.cs`, `ef-feedback-attachment-blob-store-infrastructure.cs`, and `feedback-module-infrastructure.cs`.
- Coordinate multilingual formatting and Thai font/glyph considerations in PDF/print rendering with task `665` (`kanban/to-do/665-build-typed-english-and-thai-localization-for-time-warp-apps/task.md`).

## Session

- Created: adb1dba7-bdb0-4920-b8b2-4a261e622d90 (2026-12-31)
