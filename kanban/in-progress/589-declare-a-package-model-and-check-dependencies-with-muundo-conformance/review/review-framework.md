# Review framework — task 589

**Date:** 2026-12-09
**Host task:** kanban/in-progress/589-declare-a-package-model-and-check-dependencies-with-muundo-conformance/
**Diff scope:** branch `task/589-declare-a-package-model-and-check-dependencies` vs `master` (three-dot: 535 insertions, 35 deletions, 9 files). Round 2 reviews that net diff, the restart onto public nuget.org `1.0.0-beta.6`.
**Plan / brief:** `task.md` Requirements and Goal (implementer restatement). One monorepo-only test project pins TimeWarp.Muundo.Conformance 1.0.0-beta.6 from nuget.org, declares a Ramani package model of `timewarp-architecture.slnx`, and runs `SolutionConformance.Check`. No GitHub Packages credential.
**Effort:** 2 (by-diff, 570 lines changed)
**Reviewer roster:** general
**Session IDs:** round 1 grok `01a25a48-1d7c-7623-abcc-75519a20853d`; round 2 grok `01a25b89-a4c6-7883-b26f-4676b1d9ab37`; round 3 grok `01a25d2a-69be-7af3-9a74-a4832c9dfd27`

## Budget (by-diff)

- Lines changed: 568
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, a full test run, or an audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`

## Round 2

Re-review after the restart that moved the pin to `1.0.0-beta.6` on nuget.org and removed the GitHub Packages wiring. Round 1 stays as written. Roster remains general. No screenshots were listed under `evidence/`.

## Round 3

Re-review after the fix that lifted the Components.WebAssembly family to 11.0.1 so Debug restore survives `TimeWarp.State.DevTools.Wasm` 12.0.0-beta.22. Rounds 1 and 2 stay as written. Roster remains general. No screenshots were listed under `evidence/`.
