# Round 3 — merged findings
**Date:** 2026-12-03
**Sources:** general (single orchestrator pass, effort 2; detail in `general.md`)
**Scope:** fix commit `8141cb5c9` against `8ec4dcae2`.

## Counts

Final statuses across all rounds (M1–M7):

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 3 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 0 | 1 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: aspire `web-server-resource.cs`, `publish-target.cs`, `ingress-resource.cs`; identity
  `agent-public-key.cs`
- Description: Folded Design sentences had no subject or had unbalanced parentheses.
- Source: general
- Disposition notes: Round 1 was partial. Round 2 left seven sites, and all seven were fixed in
  `8141cb5c9`. Each one names its member (AddRunModeTooling, WithDashboard, AddRunModeProject,
  ConfigureRoutes, ForwardPublicHost), and the parentheses balance. Each label was checked
  against the code.

### M2 — Severity: bug — Status: fixed
- Disposition notes: Fixed in `8ec4dcae2` (verified in round 2).

### M3 — Severity: bug — Status: fixed
- Disposition notes: Fixed in `8ec4dcae2` (verified in round 2).

### M4 — Severity: suggestion — Status: fixed
- Disposition notes: Fixed in `8ec4dcae2` (verified in round 2).

### M5 — Severity: suggestion — Status: fixed
- File: `source/libraries/timewarp-identity/ceremonies/webauthn/internal/cose-key.cs:18`
- Disposition notes: Fixed in `8141cb5c9`. The "round-1 security review" label is gone, and the
  RSA.ImportParameters weak-modulus fact stays.

### M6 — Severity: suggestion — Status: fixed
- Disposition notes: Fixed in `8ec4dcae2` (verified in round 2).

### M7 — Severity: nit — Status: fixed
- File: `page-collector.cs`, `page-source-generator.cs`, `contract-agreement-types.cs`,
  aspire-service-defaults `extensions.cs`
- Disposition notes: Fixed in `8141cb5c9`. Both repeated parentheticals and both blank lines
  inside Design regions are gone.

No new findings.

## Duplicates / conflicts

- None (single reviewer).

## Evidence

No screenshots were listed for this review.

## Plan alignment

The implement-fix-3 `## Goal (implementer restatement)` paragraph matches round-2 `merged.md`
M1, M5, and M7. No misread. The recorded gates cover a comment-only delta.
