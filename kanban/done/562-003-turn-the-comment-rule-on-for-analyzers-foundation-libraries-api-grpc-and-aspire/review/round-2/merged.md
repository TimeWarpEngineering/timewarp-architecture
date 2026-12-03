# Round 2 — merged findings
**Date:** 2026-12-03
**Sources:** general (single orchestrator pass, effort 2; detail in `general.md`)
**Scope:** fix commit `8ec4dcae2` against `8973c5270`, plus a pattern sweep of the six areas.

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 2 | 0 |
| suggestion | 1 | 2 | 0 |
| nit | 1 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: open
- File: `source/container-apps/aspire/projects/aspire-app-host/web-server-resource.cs:38`, `:40`;
  `…/aspire-app-host/publish-target.cs:157`; `…/aspire-app-host/ingress-resource.cs:162`,
  `:170-172`, `:196-197`; `source/libraries/timewarp-identity/ceremonies/agent-key/agent-public-key.cs:23`
- Description: Most round-1 sites are fixed; seven are still garbled: dangling `(` ("run mode only
  ( web-server", "Parameters ( No dashboard"), an unclosed `(generated: … templates Each`, a
  stray `)` after the removed "(round-1/round-2 lessons", "Null in publish mode" with no subject,
  "sends the destination host" with no subject, and a lowercase fragment left where the
  `Conditional:` label was dropped. `web-server-resource.cs:40` was in the round-1 site list.
- Suggestion: name the subject or member at each site and balance the parentheses.
- Source: general
- Disposition notes: round 1 → partially fixed in `8ec4dcae2`; remaining sites above.

### M2 — Severity: bug — Status: fixed
- File: nullability analyzer, ingress-resource, postgres-resources, contract-agreement-types,
  endpoint-metadata, endpoint-authorize-attribute
- Description: lost reasons and constraints.
- Source: general
- Disposition notes: fixed in `8ec4dcae2`; each reason now sits under its member (verified round 2).

### M3 — Severity: bug — Status: fixed
- File: `source/container-apps/grpc/platform/codegen/protobuf-generation-hosted-service-server.cs:8`
- Description: Design pointed at a deleted commented line.
- Source: general
- Disposition notes: fixed in `8ec4dcae2`; Design states the opt-in registration directly.

### M4 — Severity: suggestion — Status: fixed
- File: many (aspire, api, analyzers)
- Description: restatements under non-member labels.
- Source: general
- Disposition notes: fixed in `8ec4dcae2`; labels removed, duplicates deleted (checked against the
  surviving Design text), api `Run:` lines moved to Purpose.

### M5 — Severity: suggestion — Status: open
- File: `source/libraries/timewarp-identity/ceremonies/webauthn/internal/cose-key.cs:18`
- Description: one history label survived: "a round-1 security review noted …".
- Suggestion: keep the fact, drop the label.
- Source: general
- Disposition notes: round 1 → fixed everywhere else in `8ec4dcae2`.

### M6 — Severity: suggestion — Status: fixed
- File: `source/container-apps/aspire/projects/aspire-service-defaults/extensions.cs:10-14`;
  `source/container-apps/grpc/projects/grpc-server/program.cs:13-14`
- Description: opt-in guidance lost with the commented-out code.
- Source: general
- Disposition notes: fixed in `8ec4dcae2`; one Design line per opt-in with package names.

### M7 — Severity: nit — Status: open
- File: `source/analyzers/timewarp-architecture-analyzers/generators/page-collector.cs:19`;
  `…/generators/page-source-generator.cs:65`;
  `source/analyzers/timewarp-architecture-convention-analyzers/contract-agreement-types.cs:41`;
  `source/container-apps/aspire/projects/aspire-service-defaults/extensions.cs:15`
- Description: new in the fix: "(a hand-written alias)" repeats "hand-written aliases" just
  before it; stray blank lines inside two Design regions.
- Suggestion: drop the parentheticals and the blank lines.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- None between reviewers (single reviewer). Deletions in the fix that looked like lost
  constraints were checked and are duplicates of surviving Design text: GetPairedContractAssemblies
  "must not vouch" (`hosted-route-discovery.cs:20-21`), http-api-service 204 and GET/DELETE query
  string (`:12`, `:16`), aggregate-db-context deleted and child-only roots (`:16-22`, `:33-34`),
  MapDefaultEndpoints live/Development split (`extensions.cs:26-34`).
- `Q1 (2026-12-03, implementer)` dates in Open Questions match the `tw-agent-context-regions`
  format and are not M5 sites.

## Evidence

No screenshots were listed for this review.

## Plan alignment

The new `## Goal (implementer restatement)` paragraph for the fix pass matches round-1
`merged.md` M1–M6. No misread. Recorded gates (`dev build`, the two api runfile tests,
`ganda repo audit`) cover a comment-only delta; template-smoke was rightly not re-run because no
`#if` neighbour changed. Commands this round: one read-only `rg` pattern sweep over the six areas'
comment lines (to check whether M1/M5 patterns remained); no build, test, or audit.
