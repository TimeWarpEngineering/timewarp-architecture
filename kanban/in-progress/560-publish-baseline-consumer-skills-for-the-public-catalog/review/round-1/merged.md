# Round 1 — merged findings
**Date:** 2026-12-02
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 2 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: open
- File: skills/tw-agent-context-regions/SKILL.md:64
- Description: The skill names **TWPA0004** as the timewarp-architecture Purpose analyzer.
  This template reports Purpose regions as **TWA0004** (`TimeWarp.SourceGenerators`).
  `AGENTS.md:29-30` already marks TWPA0004 as wrong for this repo. The wrong id now ships in
  every generated app and on timewarp.software, and this becomes the only copy after flow task
  235 deletes the flow copy.
- Suggestion: Change `TWPA0004` to `TWA0004` and add a `why:` note. Update `AGENTS.md:29-31` in the
  same commit so it stops warning about a wrong id in the skill.
- Source: general
- Disposition notes:

### M2 — Severity: suggestion — Status: open
- File: skills/tw-dev-cli/SKILL.md:109-110
- Description: `SKILL.md` still says the `workflow.yml` baseline is "owned/scaffolded by
  `ganda repo audit`". `workflow.md` now says ganda scaffolding is optional and consumers do
  not need ganda.
- Suggestion: Reword it to match `workflow.md` and add the `why:` note.
- Source: general
- Disposition notes:

### M3 — Severity: nit — Status: open
- File: skills/tw-dev-cli/workflow.md:75-82
- Description: The `why:` line at 81 splits the "Command implementation notes" bullet list in
  two. Line 79 repeats line 75.
- Suggestion: Move `why:` below the last bullet. Drop or merge line 79.
- Source: general
- Disposition notes:

### M4 — Severity: nit — Status: open
- File: skills/tw-dev-cli/workflow.md:99
- Description: "ganda task 097" points at a private tracker. Public consumers cannot follow it.
- Suggestion: Delete the bullet, or describe the `ci` command without the private task id.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- None. Single reviewer.

## Plan alignment

- The implementer restatement matches the task. No misread.
- A `diff` of each file against timewarp-flow `master` `skills/` shows that
  `tw-agent-context-regions` (both files), `tw-runfiles`, and `tw-playwright` are identical.
  The `tw-csharp` and `tw-dev-cli` changes are the listed consumer edits, each with
  `why: timewarp-flow task 235 (2026-12-02)`. `tw-csharp-15`, `tw-dotnet-inspect`, and
  `tw-ilspy-decompile` were not copied.
- `requiredSkillFiles` has 16 rows in ordinal order, matching the 16 directories under `skills/`.
  `tw-architecture-start` was not on this branch, so there was no row to keep.
- M1 goes past the literal "Leave unchanged" note on `tw-agent-context-regions`. That note keeps
  the reference to the Purpose analyzer. It does not keep a wrong id, and this repo's own
  `AGENTS.md` says the id is wrong.

## Recorded gates

The recorded `## Results` cover the change: `lint-skills` exit 0 (16 skills), `build` exit 0,
`check-version` exit 0 with no bump needed, and the template-smoke skill assert passed (16
files). The template-smoke command as a whole exited 1. The recorded cause is MSB3030 in a later
generated test project during a NuGet cache swap, and a rebuild of that project passed. CI runs
template-smoke on the PR. This round ran no gates. The one targeted command was
`rg -n "TWPA0004" --glob '!kanban/**' .`, run to confirm M1.

## Evidence

The prompt listed no screenshots under `evidence/`. This change has no UI.
