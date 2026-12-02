# Round 1 — general
**Date:** 2026-12-02
**Scope reviewed:** `git diff master...HEAD` (five new skill directories, `template-smoke-generated-content.cs`, kitchen `task.md`)

## Summary

The change copies five skills from timewarp-flow `master` into `skills/` and adds their
`SKILL.md` paths to the template smoke list. A file-by-file `diff` against the flow copies
shows `tw-agent-context-regions`, `tw-runfiles`, and `tw-playwright` are byte-identical, and the
`tw-csharp` and `tw-dev-cli` changes are exactly the consumer-scope edits the task names, each
with the `why: timewarp-flow task 235 (2026-12-02)` note. The smoke rows are in ordinal order
and the 16 rows match the 16 directories under `skills/`. The recorded gates (lint-skills,
build, check-version, the smoke skill assert) cover the change.

The defects are in shipped skill text: one skill names a Purpose analyzer id that does not exist
in this template, and the dev CLI skill still says ganda owns `workflow.yml` after the companion
file was changed to say ganda is optional.

## Issues

### Issue 1 — Severity: bug
- File: skills/tw-agent-context-regions/SKILL.md:64
- Description: The skill says "The timewarp-architecture template enforces Purpose presence at
  build time (**TWPA0004**)." This template has no TWPA0004. Purpose regions are **TWA0004**,
  reported by `TimeWarp.SourceGenerators` (`AGENTS.md:28-31`; header comments in both
  `AnalyzerReleases.Unshipped.md` files; the convention-analyzers csproj `<Description>`).
  `AGENTS.md:29-30` already says "The cross-repo skill's id **TWPA0004** is wrong for this
  repo." Before this change the wrong id lived only in the private flow copy. Now it ships in
  every generated app, which is the template that skill names, and on timewarp.software. After
  flow task 235 deletes the flow copy, this file is the only copy. Checked with
  `rg -n "TWPA0004" --glob '!kanban/**' .`: the only hits are this line and the `AGENTS.md`
  warning about it.
  The task's "Leave unchanged" note says the reference to the Purpose analyzer stays. It does not
  require the wrong id. Correcting the id keeps the reference.
- Suggestion: Change `TWPA0004` to `TWA0004` on line 64. Add `why: timewarp-flow task 235 (2026-12-02)`
  (or this task id), the same as the other consumer edits. In the same commit, update
  `AGENTS.md:29-31`: the "cross-repo skill" warning no longer applies once the in-repo skill
  is correct.
- Status: open

### Issue 2 — Severity: suggestion
- File: skills/tw-dev-cli/SKILL.md:109-110
- Description: "the `workflow.yml` baseline is owned/scaffolded by `ganda repo audit`." The
  consumer edit in `workflow.md:7-8` and `workflow.md:16` now says ganda scaffolding is optional
  org tooling and consumers do not need ganda. The two files in the same public skill now
  disagree. ganda is private, so a consumer who reads only `SKILL.md` is sent to a tool they
  cannot get. The task listed this edit only for `workflow.md`, but the Goal says consumers keep
  `workflow.yml` and the YAML in the skill without ganda.
- Suggestion: Reword to match `workflow.md`, for example: "while the `workflow.yml` trigger is
  the YAML in [workflow.md](workflow.md); a ganda scaffold of it is optional org tooling." Add
  the `why:` note.
- Status: open

### Issue 3 — Severity: nit
- File: skills/tw-dev-cli/workflow.md:75-82
- Description: The `why:` line at line 81 sits between the first and second bullets of
  "Command implementation notes". It is not indented, so the markdown has two separate lists
  with a paragraph between them. The new sentence "Other repositories invoke the workflow step
  handlers in-process." (line 79) repeats the first sentence of the same bullet (line 75).
- Suggestion: Move the `why:` line below the last bullet (after line 87), the same as the other
  `why:` notes. Drop line 79, or merge the ganda exception into one sentence:
  "Only the `timewarp-ganda` repository runs `self-install` first, as an end-to-end test of its
  scaffold."
- Status: open

### Issue 4 — Severity: nit
- File: skills/tw-dev-cli/workflow.md:99
- Description: "Unified/extended `ci` command (release-asset upload via `gh release upload`):
  ganda task 097." points at a task in a private tracker. A consumer of the public skill cannot
  follow it, and it is a history pointer, not a rule.
- Suggestion: Delete the bullet. If the `ci` command is still worth naming, describe it without
  the private task id.
- Status: open
