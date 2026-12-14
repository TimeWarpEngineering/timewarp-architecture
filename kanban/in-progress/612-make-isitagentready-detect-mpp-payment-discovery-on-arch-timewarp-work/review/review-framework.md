# Review framework — task 612

**Date:** 2026-12-14
**Host task:** kanban/in-progress/612-make-isitagentready-detect-mpp-payment-discovery-on-arch-timewarp-work/
**Diff scope:** branch `task/612-make-isitagentready-detect-mpp-payment-discovery` vs `master` (commits `9da540bcf`, `dcc80b5db`, `5799b6bf4`; 12 files, 386 insertions, 97 deletions). Product commit `dcc80b5db`. The branch is 3 ahead and 1 behind `master`. One untracked path at review start: this `review/` tree.
**Plan / brief:** `task.md` Description, Requirements, and `## Goal (implementer restatement)`. Emit draft-01 `x-payment-info` so the isitagentready MPP check can see payable operations, keep every method, and add `x-service-info` from options.
**Effort:** 2
**Reviewer roster:** general
**Session IDs:** review oracle Grok 4.7, headless ganda task work, print mode. No vendor session id was on the prompt. Implementer session a23ef035-9ac1-406e-a231-73015e23aa57 (see `task.md` ## Session).

## Budget (by-diff)

- Lines changed: 483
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
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
