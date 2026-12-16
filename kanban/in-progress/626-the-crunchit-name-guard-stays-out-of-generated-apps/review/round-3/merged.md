# Round 3 — merged findings
**Date:** 2026-12-17
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 0 | 2 |

## Resolved prior

- M1 (suggestion): fixed in round 2. Not touched by fix-3.
- M2 (nit): wontfix in round 2. Not touched by fix-3, and the rationale still holds.

## Issues

### M3 — Severity: nit — Status: wontfix
- File: kanban/in-progress/626-the-crunchit-name-guard-stays-out-of-generated-apps/work.md:11
- Description: `## Results` says the generated app builds after fix-3. The record has no `dev template-smoke` run after the fix, and the probe does not build the generated app. The claim is inferred from the probe's no-double-blank-line assertion.
- Suggestion: Record a `./bin/dev template-smoke` run, or reword the claim to what the probe shows.
- Source: general
- Disposition notes: wontfix (review oracle, round 3). The failed CI run 49932433372 had one error, IDE2000 at the fixture line this fix changes. All other jobs passed. The probe now rejects that pattern in both generated contract files. PR CI runs `template-smoke` (default variant) on head `ab1634f5f`, and the host `ci` node blocks the merge until that run is green. Running the gate is the job of CI and the implementer's record, not this review. A fix pass only to add a recorded line would repeat what CI already checks.

## Duplicates / conflicts

- None.

## Evidence

- No screenshots were listed under `evidence/` for this walk. None were viewed.
- Commands run (read-only): `git show ab1634f5f f83977590`, `git diff <merge-base> HEAD` on the contract tests file, `grep` of the `templateRepository` regions and their surrounding lines, `file` on both contract files to check line endings, `rg` of the `.editorconfig` and props files for blank-line style options, `gh pr view 830`, `gh run list` and `gh run view 49932433372 --log-failed` for the CI failure. I ran no build, test, audit, or template-smoke. Gate results come from the implementer's recorded `## Results` and from CI.
