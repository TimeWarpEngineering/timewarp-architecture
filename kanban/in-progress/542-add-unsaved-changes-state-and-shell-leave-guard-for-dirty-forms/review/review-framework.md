# Review framework

## Budget (by-diff)

- Lines changed: 1455
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

## Scope

**Date:** 2026-11-29
**Host task:** kanban/in-progress/542-add-unsaved-changes-state-and-shell-leave-guard-for-dirty-forms/
**Diff scope:** branch `task/542-add-unsaved-changes-state-and-shell-leave-guard` vs `master` (commits a502667bf, c0a96882a, 35358b1ad)
**Plan / brief:** task.md `## Goal (implementer restatement)` and `## Description` (RFC 541 decisions 1A, 2B, 4C, bugs B2, B3)
**Effort:** 3 (by diff), roster axis general only
**Reviewer roster:** general (review oracle, claude-opus-5-5)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Zero issues is a valid outcome; do not invent findings
- Re-verify claims by reading the diff and the `## Results` / `### How to validate` record
- No full build, full test run, audit, or hooks; one targeted command per suspected bug, named in the finding
- A missing or thin recorded result is a finding
- Prior rounds are immutable; new work goes in `round-(N+1)/`
- Evidence screenshots are judged as product pages (title vs content, placement, copy)
