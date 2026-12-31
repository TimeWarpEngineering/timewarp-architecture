# RFC: Unified Live Search (Ctrl+K Entity Search + Postgres FTS & pgvector)

## Description

Applications built on `timewarp-architecture` benefit from instant `Ctrl+K` jump-to-entity navigation across domain slices backed by permission-safe PostgreSQL lexical, prefix/fuzzy, and optional semantic vector search — without requiring an external search cluster (Elasticsearch, OpenSearch, Algolia, or Typesense) outside the baseline Neon PostgreSQL topology.

Today `timewarp-architecture` already ships both a `Ctrl+K` Command Palette and a compile-time `[ReferenceableResource]` slice registry, but they are not connected and have no PostgreSQL search primitives:

- **Static-only `Ctrl+K` Command Palette:** `source/container-apps/web/projects/web-spa/features/application/modals/command-palette/CommandPalette.razor`, `features/application/command-palette/` (`command-palette-roster.cs`, `command-palette-ranker.cs`, `command-palette-row.cs`, `command-palette-runner.cs`), and `command-palette-state/` search only static client-side routes and UI actions.
- **`[ReferenceableResource]` wired only to Ask AI `@`-mentions:** `source/analyzers/timewarp-architecture-attributes/referenceable-resource-attribute.cs`, `source/analyzers/shared/referenceable-resource-shape.cs`, `source/analyzers/timewarp-architecture-convention-analyzers/referenceable-resource-analyzer.cs`, and `source/analyzers/timewarp-architecture-analyzers/generators/resource-reference-registry-generator.cs` generate a compile-time resource catalog that currently feeds only `AskReferencePicker.razor` (`source/container-apps/web/projects/web-spa/features/application/modals/agent-ask/AskReferencePicker.razor`).
- **No PostgreSQL FTS or `pgvector` support:** `source/container-apps/web/platform/postgres/` and `Directory.Packages.props` provide neither PostgreSQL `tsvector` / GIN / `pg_trgm` helpers nor `pgvector` (`Pgvector.EntityFrameworkCore`) integration.

This RFC designs from first principles a unified search architecture for the template:

1. **Federate `[ReferenceableResource]` into `Ctrl+K`** for live, permission-filtered entity navigation across slices alongside instant local page/action commands.
2. **Reusable PostgreSQL Full-Text & Trigram Search primitives** (`tsvector` + GIN + `pg_trgm` prefix/identifier matching integrated cleanly with EF Core 11 and Ramani models).
3. **Optional `pgvector` embedding & hybrid semantic search primitives** (Neon-compatible and shared cleanly with Ask AI RAG).

## Propagation

likely

## Open decisions for RFC ballot

Resolve the following numbered architectural decisions in `rfc/rfc.md` using `tw-rfc-ballot` (`ganda task work 733 --routine rfc`):

1. **Decision 1 — `Ctrl+K` federation contract, async ranking UX, and latency/debounce budget:**
   - Compare a single federated server search `[Operation]` fanning out across slice search providers against client-dispatched queries per `[ReferenceableResource]` contract.
   - Define `CommandPaletteState` debouncing, in-flight cancellation, section grouping, and keyboard selection stability so asynchronous server hits never shift the highlighted item unexpectedly as the user presses `Enter`.
2. **Decision 2 — `[ReferenceableResource]` metadata and source-generator evolution:**
   - Determine what additions (if any) `[ReferenceableResource]` (`referenceable-resource-attribute.cs` / `resource-reference-registry-generator.cs`) needs so one compile-time contract drives both Ask AI `@`-mentions (`AskReferencePicker.razor`) and `Ctrl+K` navigation (`CommandPalette.razor`) while upholding `TWA0009` slice isolation.
3. **Decision 3 — PostgreSQL FTS and trigram indexing pattern with EF Core 11, Ramani, and localization (`665`):**
   - Compare stored generated `tsvector` columns + GIN indexes vs expression indexes paired with `pg_trgm` GIN indexes for identifiers, codes, prefix typeahead, and typo tolerance.
   - Address multilingual tokenization alongside task `665` (including scripts without whitespace word boundaries such as Thai) and specify the `SmokeNoPostgres` in-memory fallback.
4. **Decision 4 — `pgvector` opt-in packaging, Neon compatibility, and embedding abstraction:**
   - Decide whether `Pgvector` / `Pgvector.EntityFrameworkCore` and `vector` extension migrations live under an opt-in `.template.config/template.json` flag or `#if postgres` module, how `Microsoft.Extensions.AI` `IEmbeddingGenerator<string, Embedding<float>>` is abstracted and faked in Jaribu tests, how embedding model/dimension migrations are managed, and how Reciprocal Rank Fusion (RRF) merges lexical and vector hits.
5. **Decision 5 — Query-level authorization, View-As, and tenant isolation enforcement:**
   - Define the structural pattern guaranteeing that permission checks, Read-Only View-As context, and Multi-Tenancy filters execute **inside** each slice's database query *prior to* `ORDER BY` and `LIMIT`, preventing unauthorized row leakage and top-K result starvation.

## Requirements

- Author `rfc/rfc.md` under this task folder following `tw-rfc-ballot` (`ganda task work 733 --routine rfc`):
  - Ground an evidence matrix in `source/analyzers/*referenceable-resource*`, `source/analyzers/timewarp-architecture-analyzers/generators/resource-reference-registry-generator.cs`, `source/container-apps/web/projects/web-spa/features/application/command-palette*`, `modals/command-palette/`, `modals/agent-ask/AskReferencePicker.razor`, `source/container-apps/web/platform/postgres/`, and `Directory.Packages.props`.
  - Separate objective invariants (pre-limit SQL authorization filtering; `TWA0009` slice isolation; deterministic keyboard highlight stability in `CommandPalette.razor`; `SmokeNoPostgres` build/test parity) from Decisions 1–5.
  - Present first-principles options, trade-offs, and an author lean for each decision.
  - Collect independent multi-reviewer ballots (including an adversarial reviewer) under `## Reviewer opinions`, re-verify falsifiable EF Core 11 / Npgsql / Neon `pg_trgm` & `vector` claims, and complete the tally table.
- Fold accepted decisions into authoritative artifacts on this host task (Design regions, skill/ADR guidance, or foundational contracts as appropriate, plus child implementation tasks created via `ganda kanban reserve --parent 733 --title "..."` with `Lands-with: 733` for multi-slice implementation — never a separate "Apply RFC resolutions" task).
- Record ballot outcomes, child task breakdown / deferrals, and validation steps in `work.md` (`## Results`).

## Out of scope

- External search engines or SaaS search dependencies (Elasticsearch, OpenSearch, Algolia, Meilisearch, Typesense).
- Unauthenticated public web-crawler indexing.
- Database-resident OCR or audio transcription pipelines.

## Checklist

- [ ] Verify evidence matrix in `rfc/rfc.md` against `[ReferenceableResource]` analyzer/generator, `CommandPalette`, `AskReferencePicker.razor`, Npgsql EF Core 11 FTS mappings, and Neon extension support
- [ ] Separate objective security/UX/isolation invariants from numbered Decisions 1–5 with first-principles options, trade-offs, and author leans in `rfc/rfc.md`
- [ ] Collect independent multi-reviewer ballots (including adversarial review) in `rfc/rfc.md` and re-verify falsifiable claims against the repo
- [ ] Complete tally table and resolve any dissent in `rfc/rfc.md`
- [ ] Fold accepted decisions into authoritative artifacts on this task and reserve child implementation tasks (`ganda kanban reserve --parent 733 --title "..."`) where implementation spans multiple slices
- [ ] Record summary, child task breakdown / deferrals, and validation commands in `work.md` (`## Results`)

## Notes

- Existing `[ReferenceableResource]` paths: `source/analyzers/timewarp-architecture-attributes/referenceable-resource-attribute.cs`, `source/analyzers/shared/referenceable-resource-shape.cs`, `source/analyzers/timewarp-architecture-convention-analyzers/referenceable-resource-analyzer.cs`, and `source/analyzers/timewarp-architecture-analyzers/generators/resource-reference-registry-generator.cs`.
- Existing Command Palette paths: `source/container-apps/web/projects/web-spa/features/application/command-palette/`, `command-palette-state/`, and `modals/command-palette/CommandPalette.razor`.
- Coordinate `pgvector` and hybrid retrieval primitives with the Ask AI & Agent Platform Upgrades RFC (RAG) and multilingual tokenization with task `665`.

## Session

- Created: adb1dba7-bdb0-4920-b8b2-4a261e622d90 (2026-12-31)
