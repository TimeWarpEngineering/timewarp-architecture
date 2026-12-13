# Review framework — task 575-007

**Date:** 2026-12-13
**Host task:** kanban/in-progress/575-007-mpp-machine-payment-protocol-discovery-and-402-rail-alongside-time-warp-402/
**Diff scope:** branch `task/575-007-mpp-machine-payment-protocol-discovery-and-402` vs `master` (implement commit `e337b6c40`, plus the kanban move and land commits). 69 files, about 3681 insertions. Product scope is `TimeWarp.402` MPP scheme and `evm` hash method, payment-gate wiring, tip / metered / checkout options, `GET /openapi.json`, and discovery docs.
**Plan / brief:** task `575-007` — MPP beside x402 on the paid routes, hash credential only, consume-once, discovery at `/openapi.json`.
**Effort:** 3 (by-diff, 3880 lines). Roster axis is general only.
**Reviewer roster:** general
**Session IDs:** review oracle, grok. Implementer session `0dfd74f6-073f-427e-84b6-6583480a3d90` (claude).

## Budget (by-diff)

- Lines changed: 3880
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
