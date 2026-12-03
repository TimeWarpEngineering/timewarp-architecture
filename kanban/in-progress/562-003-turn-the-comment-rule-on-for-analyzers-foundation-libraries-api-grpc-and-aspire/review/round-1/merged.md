# Round 1 — merged findings
**Date:** 2026-12-03
**Sources:** general (orchestrator plus three read-only area readers; full detail and site lists
in `general.md`)

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 3 | 0 | 0 |
| suggestion | 3 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: open
- File: about 50 sites in all six areas; e.g. `source/libraries/timewarp-identity/tokens/i-agent-token-store.cs:23`
- Description: Folded Purpose/Design text is garbled where task ids and `<see cref>` / `<c>` /
  `<paramref>` tags were removed by pattern: `// .` lines, subject-less `'s`, `in )`, `(, `,
  dropped type and attribute names ("array of items of type .", "Pair with exactly one of or"),
  dangling `(` from a stripped "(see Design)", fused `.:` sentences, history stubs ("replaced
  in."), and `<param>` text concatenated without parameter names (`common-server-module.cs`
  AddOpenApi). Site list in `general.md` Issue 1.
- Suggestion: hand-edit each site: name the subject, restore the type or member name, drop stubs,
  close or drop parentheses. Sweep added comment lines for `// .`, ` 's `, ` ). `, `(, `, ` .`,
  `.:`, trailing `(`.
- Source: general
- Disposition notes:

### M2 — Severity: bug — Status: open
- File: `source/analyzers/timewarp-architecture-convention-analyzers/contract-nullability-validator-analyzer.cs:7`; `source/container-apps/aspire/projects/aspire-app-host/ingress-resource.cs:119-120,175`; `…/postgres-resources.cs:119-121`; `…/contract-agreement-types.cs`; `…/models/endpoint-metadata.cs`; `…/endpoint-authorize-attribute.cs`
- Description: Reasons and constraints were dropped or truncated instead of folded. The
  nullability analyzer's Design points to "the XML doc on the class", which this commit deleted,
  so its rationale is gone; the ingress `/api/` single-route reason (tie → 500
  `AmbiguousMatchException`) and the ingress-port `publishValueAsDefault` reason were cut off; and
  three analyzer constraints were not recorded. Details in `general.md` Issue 2.
- Suggestion: fold each into Design under the member name; remove the dangling XML-doc pointer.
- Source: general
- Disposition notes:

### M3 — Severity: bug — Status: open
- File: `source/container-apps/grpc/platform/codegen/protobuf-generation-hosted-service-server.cs:7`
- Description: Design says the `AddHostedService` line "stays commented in program.cs", but this
  commit deleted that line from `grpc/projects/grpc-server/program.cs`. Design contradicts the code.
- Suggestion: state the opt-in directly (add `AddHostedService<ProtobufGenerationHostedService>()`
  in grpc-server `program.cs` when wanted).
- Source: general
- Disposition notes:

### M4 — Severity: suggestion — Status: open
- File: many; e.g. `source/container-apps/aspire/projects/aspire-app-host/program.cs:42-45`
- Description: 40-60 folded lines restate the code or duplicate Design text, often under
  `Conditional:`, `Main:`, or `This file:` labels that are not members. Examples in `general.md`
  Issue 4.
- Suggestion: delete restatements and duplicates; keep the why under the real member name; move
  the api test "This file: … Run:" text to Purpose.
- Source: general
- Disposition notes:

### M5 — Severity: suggestion — Status: open
- File: many; e.g. `source/analyzers/timewarp-architecture-analyzers/generators/fast-endpoint-source-generator.cs:41`
- Description: History TWA0054 does not catch survived in regions: finding ids (`F-003` … `F-014`),
  bare task ids (464, 461, 086, 089, pre-096), review-round labels ("round-1 finding M2",
  "round-2 finding M9"), decision dates ("Steve, 2026-11-05", "2026-08-05", "Re-tested
  2026-10-02"), and a line number ("(:117)"). Site list in `general.md` Issue 5.
- Suggestion: keep the decision or invariant; drop the id, date, round label, or line number.
- Source: general
- Disposition notes:

### M6 — Severity: suggestion — Status: open
- File: `source/container-apps/aspire/projects/aspire-service-defaults/extensions.cs`; `source/container-apps/grpc/projects/grpc-server/program.cs`
- Description: Deleting the commented-out opt-in code (correct under the rule) also deleted the only
  guidance a generated app had for the Prometheus exporter and scrape endpoint, the Azure Monitor
  exporter, gRPC client instrumentation (with package names), and the grpc-server macOS note.
- Suggestion: one Design line per file naming the opt-ins and packages, or wontfix with a reason.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- The three area readers each reported the garbled-fold pattern; collapsed into M1 (strongest
  severity bug). Lost reasons reported by the analyzers and aspire readers are M2.
- Dropped as not findings after checking: the `using TimeWarp.Identity;` removal (served only a
  deleted cref; avoids IDE0005); "405 bug class" (HTTP status, not a task id); the
  `Q1 (2026-12-03, implementer)` Open Questions format (mandated by `tw-agent-context-regions`);
  the `ingress-route-prefix-generator.cs:309` "(task 107)" text and the diagnostic description
  strings (emitted or descriptor text, not comments); a claimed lost walk-only-marked-assemblies
  constraint in `hosted-route-discovery.cs` (already in Design).

## Evidence

No screenshots were listed for this review.

## Plan alignment

`## Goal (implementer restatement)` matches the task: the pin was already at `1.0.0-beta.18`
(commit `0c5b9c1f6`, before this task), the package ships TWA0053/TWA0054, and 562-002 is still in
to-do so generator-emitted text correctly stayed. No misread. The recorded gates (`dev build`,
`template-smoke --matrix`, two api runfile tests, `ganda repo audit`) cover the configuration
change; they cannot catch region-text quality, which is what this round found.
