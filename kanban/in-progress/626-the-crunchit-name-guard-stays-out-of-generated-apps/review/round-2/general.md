# Round 2 — general
**Date:** 2026-12-17
**Scope reviewed:** fix delta since round 1: commit `26c2368c4` (`tests/tools/dev-cli-tests/shipping-source-scan.cs` new, `design-system-name-guard-generation.cs`, `design-system-name-guard-generation-tests.cs`, `work.md`) and kanban commit `ff02aeb63`.

## Summary

The fix replaces the hand-kept `ShippingRoots` list with `ShippingSourceScan`. It reads the `(true)` modifier excludes from `.template.config/template.json`, turns each glob into a regex (`**/` to `(?:.*/)?`, `**` to `.*`, `*` to `[^/]*`), prunes literal `dir/**` stems while walking, and scans every remaining `.cs` and `.razor` file under the repository root. `tools/dev-cli` is now scanned. Flag-conditioned excludes stay in the scan, which is correct because those files ship when the flag is on. The test pins the behavior three ways: `tools/dev-cli/dev.cs` and the design-system fixture are scanned, and `tools/dev-cli/services/client-name-scan.cs` (an unconditional exclude) is not. That catches a glob translator regression in either direction. Round 1 M1 is fixed. One new nit: the walked set is a superset of what ships, not the exact set that the Purpose and Results describe.

## Resolved prior

- M1 (suggestion): fixed. `tools/dev-cli` is scanned, and the roots and exclusions come from `template.json` as suggested.

## Issues

### Issue 1 — Severity: nit
- File: tests/tools/dev-cli-tests/shipping-source-scan.cs:2
- Description: The Purpose says the class lists "the .cs and .razor files generation keeps", and `work.md` says that set "is this repository minus the unconditional excludes". The template pack (`timewarp-templates/source/timewarp-architecture-template/timewarp-architecture-template.csproj:27-69`) packs only `source/`, `tests/`, `msbuild/`, `tools/dev-cli/`, `skills/` (minus `analysis/`), `.github` parts, and the kanban `.gitkeep` files. The walk therefore also reads tracked files that never ship: `evals/contracts/fixtures/*.cs`, `evals/non-contracts/sealed-record-dto.cs`, `goldens/ingress/WebServerApiRoutePrefixes.g.cs`, and `kanban/done/238-…/research/run-rank-experiment.cs`, plus any untracked `.cs` in the working tree. The set is a conservative superset: no shipped file is missed. A composed client name in a `kanban/` research script, a place `dev check-client-names` deliberately skips, would still fail this test.
- Suggestion: Say "superset" in the Purpose, or intersect the walk with the pack project's `Content Include` roots.
- Status: open
