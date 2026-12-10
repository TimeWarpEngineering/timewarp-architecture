# Review framework — task 584

**Date:** 2026-12-10
**Host task:** kanban/in-progress/584-feature-filename-grammar-compile-one-suffix-into-several-projects/
**Diff scope:** branch `task/584-feature-filename-grammar-compile-one-suffix-into` vs `master` (ahead 4). Product diff is 9 files, 574 lines changed with the kanban move included in that count. Grammar JSON, generator, generated `.g.cs` and the web/api/grpc `.g.props`, analyzer and generator tests, `skills/tw-feature-placement/SKILL.md`.
**Plan / brief:** Include-list form so one feature-filename suffix compiles into several projects. `-model.cs` compiles into `{family}-domain` and `{family}-infrastructure` with no `{family}-model` project. Prove it with a fixture, not Role. Document it in `tw-feature-placement`.
**Effort:** 2
**Reviewer roster:** general
**Session IDs:** review oracle Grok session `01a25eba-c019-75f1-9c76-310bdda4983b` (2026-12-10). Implementer session `cc6d96f9-ec62-4c0a-8953-01e43a542d25` (claude).

## Budget (by-diff)

- Lines changed: 574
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
