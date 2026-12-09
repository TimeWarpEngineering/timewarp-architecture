# Review framework — task 582

**Date:** 2026-12-09
**Host task:** kanban/in-progress/582-investigate-yarp-http-port-63620-collision-under-aspire-isolated-mode/
**Diff scope:** branch `task/582-investigate-yarp-http-port-63620-collision-under` vs `master` (product: `source/container-apps/aspire/projects/aspire-app-host/ingress-resource.cs`, `tests/container-apps/aspire/aspire-tests/closed-box-app-host-guard-tests.cs`; kitchen: this task's `task.md`). Uncommitted edits under `review/` are this round.
**Plan / brief:** Find why `aspire start --isolated` keeps the YARP ingress `http` port at 63620 and aborts beside a running `dev run`, and land the fix when it is small. The landed fix drops both ingress pins when `DcpPublisher:RandomizePorts` is true, so `http` stays proxied on a dynamic port. `dev run` keeps 63610/63620 and the in-process http bind.
**Effort:** 2 (general only)
**Reviewer roster:** general
**Session IDs:** grok session 01a258b5-2625-7350-bce3-b520051351b0 (review oracle, 2026-12-09). Implementer session b747cf5b-0d48-49fd-834a-9223310491bd.

## Budget (by-diff)

- Lines changed: 276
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
