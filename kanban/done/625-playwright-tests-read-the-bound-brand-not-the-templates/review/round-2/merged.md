# Round 2 — merged findings
**Date:** 2026-12-17
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: tests/container-apps/web/web-spa-playwright-tests/drawer-page-asserts.cs:124
- Description: The drawer suite waited for the literal template home heading, so a
  configuration-only rebrand of `ProductName` timed out there.
- Suggestion: Read the bound `ProductName`, run the drawer method on the rebranded host, and name the
  drawer suite in `tw-brand` Verify.
- Source: general (round 1)
- Disposition notes: Fixed in 2ec08424b. The wait takes `"Welcome to " + BoundBrand.Read(hostGraph).ProductName`
  (`drawer-playwright-tests.cs:142`). `Suites_Given_A_Rebranded_Host_` runs the method under
  Northwind Traders (`bound-brand-playwright-tests.cs:38-39`). `skills/tw-brand/SKILL.md:115` names
  the drawer suite. Recorded: build 0/0, plus a PASS for the two-file run (bound-brand 109.3s, drawer 28.6s).

## Duplicates / conflicts

- None (single reviewer).

## Evidence

No screenshots were listed under `evidence/` for this review; none viewed.
