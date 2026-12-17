# Review framework — task 631

**Date:** 2026-12-17
**Host task:** kanban/in-progress/631-generated-app-builds-with-api-off-and-grpc-on/
**Diff scope:** branch `task/631-generated-app-builds-with-api-off-and-grpc-on` vs merge-base `ede326092` (master). Product commit `01b74d7f5`. Kitchen land `509708158`. Master is two kanban-only land commits ahead (`598861b61`, `65422017b`); those commits do not contain the product fix.
**Plan / brief:** `task.md` — SmokeNoApi (`--api false`, grpc on) fails CS0103 because generated `ingress-resource.cs` keeps the grpc route that reads `appHostProjects` and the parameterless `ConfigureRoutes`. Record the cause from the generated file, fix the template with no suppression, and fix or list every other use of the same directive form. `./bin/dev build` and `./bin/dev template-smoke --matrix` are the gates.
**Effort:** 2 (general only)
**Reviewer roster:** general
**Session IDs:** review oracle Grok `01a282f5-2de6-7002-a2bd-c6b27a544811`, ganda session `2228715`. Implementer session `a8b1e817-11f3-4e66-804e-d2b1dd52998a` (claude-opus-5-5).

## Budget (by-diff)

- Lines changed: 269
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Apply the `tw-review-standards` **Evidence policy** and **Review rubric**
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the `## Results` and `### How to validate` record in the kitchen `work.md`
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
