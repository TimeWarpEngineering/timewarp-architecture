# RFC: Charting Component Suite & Live Query-Backed Customizable Dashboards

## Description

Analytical, financial, and operational screens in `timewarp-architecture` applications need a complete, accessible, theme-token-integrated charting component suite and customizable dashboard boards where every rendered metric or chart executes a compiled, permission-checked server query and states its data source and counting methodology.

Today `timewarp-architecture` includes only a minimal static SVG line-chart sample in `web-spa`:

- `source/container-apps/web/projects/web-spa/components/elements/` — `ChartCard.razor` (`.css`), `LineChart.razor` (`.css`), `ChartLegendItem.razor` (`.css`), `line-chart-series.cs`, and `chart-series-tone.cs` (static SVG polyline without interactive tooltips, hover scrubbing, bar/stacked/area/pie/donut types, or axis collision layout).
- `source/container-apps/web/projects/web-spa/features/design-system/samples/ChartFrameSample.razor` — static design-system sample.
- `source/container-apps/web/projects/web-spa/wwwroot/css/tokens.css` — defines `--twe-*` CSS custom property role tokens (`tw-blazor-css-strategy`, `tw-brand`), with `<style>` tags banned inside Razor components.
- Zero customizable widget-board layout, drag-reorder persistence, or typed query-backed dashboard widget contracts exist in `source/`.

This RFC designs from first principles two composable `web-spa` / `web` capabilities:

1. **Charting Component Suite:** Bar (grouped and stacked), area, line, pie/donut, and KPI stat/sparkline components with interactive tooltips, pointer and keyboard hover scrubbing, accessible ARIA/table semantics, crisp `@media print` rendering, and live light/dark + `--twe-*` role-token integration.
2. **Live Query-Backed, Drag-Reorderable Widget Board Primitive:** Customizable dashboard boards where widgets persist **typed query specifications** (referencing compiled `[Operation]` query contracts + validated parameters — **never** static or LLM-authored number arrays) and render a mandatory **"Source & How this is counted"** provenance footer.

## Propagation

likely

## Open decisions for RFC ballot

Resolve the following numbered architectural decisions in `rfc/rfc.md` using `tw-rfc-ballot` (`ganda task work 734 --routine rfc`):

1. **Decision 1 — Chart rendering engine (first-party Blazor SVG + focused TS interop vs wrapped JS charting library):**
   - Compare building a first-party Blazor SVG component suite (extending `ChartCard.razor` / `LineChart.razor` with a small colocated TypeScript pointer/resize module under `source/features/`, zero heavy npm dependencies, native SSR prerendering, and direct `--twe-*` CSS token binding) against wrapping **Apache ECharts** or **Chart.js** via JS interop across bundle weight, SSR first-paint fidelity (`tw-blazor-css-strategy`), dynamic theme/brand switching, `@media print` quality, keyboard/screen-reader accessibility, and maintenance scope.
2. **Decision 2 — Component API, series/axis grammar, and locale-aware formatting:**
   - Define the typed Blazor parameter and data-series model across categorical, time-series, stacked, and proportional charts, semantic series tones extending `chart-series-tone.cs`, skeleton/empty/`SharedProblemDetails` states inside `ChartCard`, and explicit currency/number/calendar formatting aligned with task `665`.
3. **Decision 3 — Live widget query-spec contract, mandatory provenance footer, and `TimeWarp.State` lifecycle:**
   - Specify how a persisted widget binds to a compile-time-verified query descriptor (operation identifier + validated filter/date-window parameters resolved live through `TimeWarp.Mediator` / REST contracts under the viewer's permissions) so **static data arrays cannot be persisted as dashboard widgets**.
   - Define the mandatory **"Source & How this is counted"** metadata contract (authoritative slice/entity, inclusion/exclusion rules, time window/as-of timestamp, optional drill-down `RouteLink`) and `TimeWarp.State` concurrent loading, caching, and refresh semantics.
4. **Decision 4 — Drag-reorderable / resizable widget board UX and persistence schema:**
   - Design the responsive CSS Grid board layout, pointer + keyboard-accessible reordering (evaluating native PointerEvents/HTML5 + CSS Grid vs third-party grid scripts), and persistence hierarchy (role/default board templates, per-principal customizations, and optional shared boards in PostgreSQL with `SmokeNoPostgres` fallback).
5. **Decision 5 — Ask AI & WebMCP integration ("Pin this chart to my dashboard"):**
   - Define how `AgentAsk` and WebMCP (`WebMcpAgentSurface.razor`) discover dashboard-eligible query contracts, preview a live server-evaluated chart in conversation from a validated query specification (guaranteeing every plotted value comes from deterministic code over real data, never LLM-emitted numbers), and let the user pin that live query widget onto a board.

## Requirements

- Author `rfc/rfc.md` under this task folder following `tw-rfc-ballot` (`ganda task work 734 --routine rfc`):
  - Ground an evidence matrix in `source/container-apps/web/projects/web-spa/components/elements/Chart*`, `LineChart*`, `features/design-system/samples/ChartFrameSample.razor`, `wwwroot/css/tokens.css`, `skills/tw-blazor/`, `skills/tw-blazor-css-strategy/`, `skills/tw-brand/`, and `features/application/agent/`.
  - Separate objective invariants (no `<style>` elements in Razor components; component CSS consumes `--twe-*` role tokens only; zero Tailwind; widgets never persist static or LLM-invented data arrays; every dashboard widget displays a verified `"Source & How this is counted"` footer; component handlers dispatch `TimeWarp.State` actions per `tw-blazor`) from Decisions 1–5.
  - Present first-principles options, trade-offs, and an author lean for each decision.
  - Collect independent multi-reviewer ballots (including an adversarial reviewer) under `## Reviewer opinions`, re-verify falsifiable claims against the codebase, and complete the tally table.
- Fold accepted decisions into authoritative artifacts on this host task (Design regions, skill/ADR guidance, or foundational contracts as appropriate, plus child implementation tasks created via `ganda kanban reserve --parent 734 --title "..."` with `Lands-with: 734` for multi-slice implementation — never a separate "Apply RFC resolutions" task).
- Record ballot outcomes, child task breakdown / deferrals, and validation steps in `work.md` (`## Results`).

## Out of scope

- Arbitrary end-user raw SQL query builders (widgets bind strictly to compiled, authorized query contracts).
- 3D WebGL scientific or geospatial rendering engines.
- Static image-model charts or persisted LLM-authored data series.

## Checklist

- [ ] Verify evidence matrix in `rfc/rfc.md` against `ChartCard.razor`, `LineChart.razor`, `tokens.css`, `tw-blazor`, `tw-blazor-css-strategy`, `tw-brand`, and `WebMcpAgentSurface.razor`
- [ ] Separate objective data-integrity and Blazor/CSS invariants from numbered Decisions 1–5 with first-principles options, trade-offs, and author leans in `rfc/rfc.md`
- [ ] Collect independent multi-reviewer ballots (including adversarial review) in `rfc/rfc.md` and re-verify falsifiable claims against the repo
- [ ] Complete tally table and resolve any dissent in `rfc/rfc.md`
- [ ] Fold accepted decisions into authoritative artifacts on this task and reserve child implementation tasks (`ganda kanban reserve --parent 734 --title "..."`) where implementation spans multiple slices
- [ ] Record summary, child task breakdown / deferrals, and validation commands in `work.md` (`## Results`)

## Notes

- Existing chart elements: `source/container-apps/web/projects/web-spa/components/elements/ChartCard.razor`, `LineChart.razor`, `ChartLegendItem.razor`, `line-chart-series.cs`, `chart-series-tone.cs`, and `source/container-apps/web/projects/web-spa/features/design-system/samples/ChartFrameSample.razor`.
- Coordinate with Ask AI & Agent Platform Upgrades (deterministic numeric/claim verification) and Shared Document Import/Export (`@media print` layout rules).

## Session

- Created: adb1dba7-bdb0-4920-b8b2-4a261e622d90 (2026-12-31)
