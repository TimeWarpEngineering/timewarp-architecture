# Review framework

## Budget (by-diff)

- Lines changed: 356
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Round 5 scope

Fix commit `bc2eaa91c` (M8 fix pass) against `a3c9e4920`. Effort 2. Roster: general, in a single
pass. The ground rules below still apply. Outcome: M8 fixed, no new findings, 0 open;
disposition `clean`.

## Round 4 scope

CI fix commits `1c02219c5` and `477f34d37` against `7f2bc871c` (typed-id OpenAPI descriptions),
plus the OpenAPI text the round-1 strip removed from other foundation and library types.
Effort 3. Roster: general, in a single pass. The ground rules below still apply. Outcome: M8
(bug) open; fix pass requested.

## Round 3 scope

Fix commit `8141cb5c9` (implement-fix-3) against `8ec4dcae2`. Effort 2. Roster: general, in a
single pass. The ground rules below still apply. Outcome: 0 open; disposition `clean`.

## Round 1 framework — task 562-003

**Date:** 2026-12-03
**Host task:** kanban/in-progress/562-003-turn-the-comment-rule-on-for-analyzers-foundation-libraries-api-grpc-and-aspire/
**Diff scope:** implementation commit `ea07b83ae` against its parent `1f04aa6fc` (branch
`task/562-003-turn-the-comment-rule-on-for-analyzers-foundation`; the 562-007 commits below it
on the branch are a separate task and are out of scope). 282 files: `.editorconfig`, the
kanban card, and 279 `.cs` files under `source/analyzers`, `source/foundation`,
`source/libraries`, `source/container-apps/{api,grpc,aspire}`.
**Plan / brief:** turn TWA0053 / TWA0054 on at warning in six areas, configure the allowed
prefixes, and strip comments using the parent 562 handling list.
**Effort:** 3. **Reviewer roster:** general (one orchestrator pass plus three read-only
helper readers split by area: analyzers; foundation + libraries; api + grpc + aspire).
**Session IDs:** review oracle (Claude Opus 5.5, ganda task-work print mode); implementer
session 6ef7f9ad-85c5-48e9-bb90-488a541d4fa0 (grok).

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading
  the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to
  the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the
  command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
