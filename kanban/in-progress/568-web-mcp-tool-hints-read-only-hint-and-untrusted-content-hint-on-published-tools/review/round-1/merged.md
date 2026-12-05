# Round 1 — merged findings
**Date:** 2026-12-05
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

None.

## Duplicates / conflicts

- Single reviewer. Nothing to collapse.

## Evidence

- `evidence/home.png` — opened and judged as the product page. Route `/`, anonymous visitor, the page the WebMCP list was published on. The main heading is **TimeWarp.Architecture**. The first card is "Welcome to TimeWarp.Architecture" and describes the distributed .NET application; the next card is the stack; the last is passkey sign-in with a Sign in button. Home is the selected item in the left nav. The shell places brand, search, Ask Akili, theme, and account in the top bar, and Site map plus version 2.0.0.0 in the footer. Title, placement, and copy agree: this is the Home page, not a debug view of tool annotations. The hints are not visible, which matches the recorded result that this change has no visible UI and that the proof is the test log line `WEBMCP-PROOF`.
