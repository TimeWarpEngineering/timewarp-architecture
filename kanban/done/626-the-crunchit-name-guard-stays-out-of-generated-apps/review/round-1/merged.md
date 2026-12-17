# Round 1 — merged findings
**Date:** 2026-12-17
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: suggestion — Status: open
- File: tests/tools/dev-cli-tests/design-system-name-guard-generation.cs:35
- Description: The `ShippingSources_Given_` scan covers only `source`, `tests/container-apps`, and `tests/common`. `tools/dev-cli/` also ships in generated apps (task 530; `template.json` excludes only named files under it). A composed client name in a shipping dev-cli file would pass the scan that enforces checklist item 2, and the root list is a hand-kept copy of what `template.json` ships.
- Suggestion: Add `tools/dev-cli` to `ShippingRoots`. Today it has no composed client name, so this adds no hit. Better: take the roots and exclusions from `.template.config/template.json`.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- None.

## Evidence

- No screenshots were listed under `evidence/` for this walk. None were viewed.
- Commands run (read-only): `git diff master...HEAD`, `grep` of `.template.config/template.json` for the `templateRepository` symbol and the excludes, `rg 'string\.Concat\("' tools/dev-cli skills`. I ran no build, test, or audit. Those results come from the implementer's recorded `## Results`: build 0/0, contract tests PASS, name-guard generation tests PASS.
