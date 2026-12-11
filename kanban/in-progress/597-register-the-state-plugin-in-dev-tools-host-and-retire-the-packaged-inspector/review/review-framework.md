# Review framework — task 597

**Date:** 2026-12-11
**Host task:** kanban/in-progress/597-register-the-state-plugin-in-dev-tools-host-and-retire-the-packaged-inspector/
**Diff scope:** branch `task/597-register-the-state-plugin-in-dev-tools-host-and` vs `master` (commits `e6b8eb5ff`..`d299543bb`, product diff plus the task kitchen). One untracked path at review start: this `review/` tree.
**Plan / brief:** `task.md` Description, Requirements, Acceptance criteria, and `## Goal (implementer restatement)`. Register `TimeWarp.DevTools.State` 1.0.0-beta.4 in `dev-tools-host`, point web-server and web-spa exporters at resource `timewarp-dev-tools`, and retire the packaged inspector.
**Effort:** 2
**Reviewer roster:** general
**Session IDs:** review oracle Grok, session 01a264c0-df6c-7b53-ade3-a2b486f3edbc. Implementer session 4d99e949-9f03-4397-8702-4a7611e695c6 (see `task.md` ## Session).

## Budget (by-diff)

- Lines changed: 603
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
