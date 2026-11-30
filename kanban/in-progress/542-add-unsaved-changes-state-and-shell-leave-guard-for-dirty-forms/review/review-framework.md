# Review framework

## Budget (by-diff)

- Lines changed: 2276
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

## Round 2 scope

**Date:** 2026-11-30
**Diff scope:** fix commit fa0210f7d (round 1 M1–M4) on top of the round 1 scope, plus a re-read of the shell pieces it touches; branch head 95bd675ec
**Effort:** 3 (by diff, 1997 lines), roster axis general only, turn cap 200
**Reviewer roster:** general (review oracle, claude-opus-5-5)

## Round 3 scope

**Date:** 2026-11-30
**Diff scope:** branch head a6629060c vs `master` (merge base 8546765e0). The delta since round 2 (95bd675ec) is kitchen-only: `task.md` Results, Review, and Session lines (e82186a8d, 216338ffd) and the round 2 review files. No product file changed. The product diff (22 files, +1695 / -4) got a second full read for anything rounds 1 and 2 missed.
**Effort:** 3 (by diff, 2114 lines), roster axis general only, turn cap 200
**Reviewer roster:** general (review oracle, claude-opus-5-5)

## Round 4 scope

**Date:** 2026-11-30
**Diff scope:** round 3 head a6629060c to branch head ebe358516. Product and test delta: c6ab396a1 (registers `NavigationPromptGate` on the in-proc sign-out host after PR #726 `ci (integration)` failed) and d8d66ac60 (audit fixes in `Directory.Packages.props`). The rest is kitchen commits.
**Effort:** 3 (by diff, 2276 lines), roster axis general only, turn cap 200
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
