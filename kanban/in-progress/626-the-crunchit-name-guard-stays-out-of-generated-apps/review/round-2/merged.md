# Round 2 — merged findings
**Date:** 2026-12-17
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 0 | 1 |

## Issues

### M1 — Severity: suggestion — Status: fixed
- File: tests/tools/dev-cli-tests/shipping-source-scan.cs:1
- Description: (round 1) The shipping-source scan covered only `source`, `tests/container-apps`, and `tests/common`, so `tools/dev-cli`, which ships, was not scanned.
- Suggestion: Add `tools/dev-cli`, or take the roots and exclusions from `.template.config/template.json`.
- Source: general (round 1)
- Disposition notes: Fixed in `26c2368c4`. `ShippingSourceScan` walks the repository, skips the `(true)` excludes from `template.json`, and keeps flag-conditioned excludes in the scan. The test asserts that `tools/dev-cli/dev.cs` and the design-system fixture are scanned and that `tools/dev-cli/services/client-name-scan.cs` is not. Verified by reading the diff and the recorded `## Results` (build 0/0; `Generate_Given_` and `ShippingSources_Given_` PASS).

### M2 — Severity: nit — Status: wontfix
- File: tests/tools/dev-cli-tests/shipping-source-scan.cs:2
- Description: The Purpose ("the .cs and .razor files generation keeps") and the `work.md` restatement describe the walked set as exact. It is a superset. The template pack project packs only `source/`, `tests/`, `msbuild/`, `tools/dev-cli/`, `skills/` and a few single files, so the walk also reads `evals/**/*.cs`, `goldens/ingress/*.g.cs`, one `kanban/done/…/research/*.cs`, and any untracked `.cs` file. No shipped file is missed. The cost is a possible false failure on a non-shipping file, for example a kanban research script, which `dev check-client-names` deliberately skips.
- Suggestion: Say "superset" in the Purpose, or intersect the walk with the pack project's `Content Include` roots.
- Source: general
- Disposition notes: wontfix (review oracle, round 2). The error only goes the safe way: the guard cannot miss a shipped file, and the recorded run passes on today's tree. Intersecting with the pack csproj would add a second parser to keep in sync, which costs more than the rare false failure it prevents. If a non-shipping file ever trips the test, the fix is the pack-root intersection named above.

## Duplicates / conflicts

- None.

## Evidence

- No screenshots were listed under `evidence/` for this walk. None were viewed.
- Commands run (read-only): `git show 26c2368c4`, a parse of `.template.config/template.json` modifiers (conditions and exclude lists), `rg` of the template pack csproj `Content Include` rules, and `git ls-files '*.cs' '*.razor'` grouped by top-level directory. I ran no build, test, or audit. Gate results come from the implementer's recorded `## Results`.
