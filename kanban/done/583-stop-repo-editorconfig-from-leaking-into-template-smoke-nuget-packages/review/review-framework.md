# Review framework — task 583

**Date:** 2026-12-08
**Host task:** `kanban/in-progress/583-stop-repo-editorconfig-from-leaking-into-template-smoke-nuget-packages/`
**Diff scope:** branch `task/583-stop-repo-editorconfig-from-leaking-into-template` vs `master` (`2e57ce92d`, `b7e997a11` — 5 files, 118 insertions / 5 deletions)
**Plan / brief:** Write a `root = true` `.editorconfig` boundary at `artifacts/template-smoke/` and `artifacts/template-publish-smoke/` via `TemplateSmokePackageCache.WriteEditorConfigBoundary` so Roslyn stops walking up from restored NuGet `contentFiles` to the monorepo `.editorconfig`, without moving `nuget-packages` or weakening analyzer rules.
**Effort:** 1 (general only)
**Reviewer roster:** general
**Session IDs:** 8e1ea88d-a2b5-4f44-a07a-6059bd084c32 (Antigravity review oracle)

## Budget (by-diff)

- Lines changed: 123
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
