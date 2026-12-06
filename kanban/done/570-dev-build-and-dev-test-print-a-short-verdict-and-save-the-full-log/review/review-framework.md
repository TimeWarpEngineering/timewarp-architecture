# Review framework — task 570

**Date:** 2026-12-06
**Host task:** kanban/in-progress/570-dev-build-and-dev-test-print-a-short-verdict-and-save-the-full-log/
**Diff scope:** branch `task/570-dev-build-and-dev-test-print-a-short-verdict-and` vs `master` (three-dot). Product commit `3a1bc5935` — `skills/tw-dev-cli/SKILL.md`, `tools/dev-cli/endpoints/build-command.cs`, `tools/dev-cli/endpoints/test-command.cs`, `tools/dev-cli/services/build-output.cs`, `tools/dev-cli/services/dev-log.cs`, `tests/tools/dev-cli-tests/build-output-tests.cs`, `tests/tools/dev-cli-tests/dev-log-tests.cs`, `tests/tools/dev-cli-tests/dev-cli-tests.csproj`. Kanban move commits are not product behavior.
**Plan / brief:** `dev build` and `dev test` print a short default (step or run lines, failures, one verdict) and write the full tool output to `artifacts/dev-logs/<verb>.log`.
**Effort:** 2
**Reviewer roster:** general
**Session IDs:** review oracle Grok session `75e4148f-da7c-402c-ba6d-930af9a3be46`; implementer session `4a16ded2-eb97-4a28-9690-e2a4601b18e0`

## Budget (by-diff)

- Lines changed: 768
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
