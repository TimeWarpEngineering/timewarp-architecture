# Review framework — task 574

**Date:** 2026-12-08
**Host task:** kanban/in-progress/574-git-init-in-the-dev-cli-and-tests-ignores-an-inherited-git-environment/
**Diff scope:** branch `task/574-git-init-in-the-dev-cli-and-tests-ignores-an` vs `master` (three-dot). Product commit `1808f30aa` — `.template.config/template.json`, `tools/dev-cli/services/git-new-repo.cs`, `tools/dev-cli/services/template-smoke/template-smoke-dev-cli.cs`, `tools/dev-cli/endpoints/template-publish-smoke-command.cs`, `tests/tools/dev-cli-tests/git-new-repo-tests.cs`, `tests/tools/dev-cli-tests/client-name-scan-tests.cs`, `tests/tools/dev-cli-tests/dev-cli-tests.csproj`, `tests/tools/architecture-start-sandbox/architecture-start-sandbox-support-tests.cs`, `tests/tools/architecture-start-sandbox/architecture-start-sandbox-tests.cs`, `tests/tools/architecture-start-sandbox/global-usings.cs`. Kanban move commits are not product behavior.
**Plan / brief:** One helper makes a new git repo with the inherited git environment cleared, refuses an existing repo, and checks the git dir afterwards. The four named callers use it. Tests cover the two incident cases on a throwaway bare repo.
**Effort:** 2
**Reviewer roster:** general
**Session IDs:** review oracle Grok session `01a2567f-5153-7643-ab4f-6b6014871ab0`; implementer session `56d80e3f-0f2e-4bbf-b11a-29788c4e4529`

## Budget (by-diff)

- Lines changed: 672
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
