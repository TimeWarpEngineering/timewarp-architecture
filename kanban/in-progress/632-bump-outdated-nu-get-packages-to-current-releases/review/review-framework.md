# Review framework — task 632

**Date:** 2026-12-17
**Host task:** kanban/in-progress/632-bump-outdated-nu-get-packages-to-current-releases/
**Diff scope:** branch `task/632-bump-outdated-nu-get-packages-to-current-releases` vs merge-base with `master` (`git diff master...HEAD`). Product files: `Directory.Packages.props`, `source/container-apps/aspire/projects/aspire-app-host/ingress-resource.cs`. Kitchen: `task.md`, `work.md`.
**Plan / brief:** `task.md`. Bump the 14 pins in the table to those targets (or a later stable). Microsoft.CodeAnalysis.CSharp, CSharp.CodeStyle, CSharp.Workspaces, and Workspaces.MSBuild stay on 5.12.0. MessagePack 4 keeps its pin, and the comment names 4.x and task 632. `dev build` is 0 warnings and 0 errors with no new suppressions. aspire-tests, the listed `dev test` projects, `dev template-smoke --matrix`, and `ganda nuget outdated` listing none of the 14.
**Effort:** 1 (general only)
**Reviewer roster:** general
**Session IDs:** review oracle (grok), effort 1, round 1. Implementer sessions are in `work.md` ## Session.

## Budget (by-diff)

- Lines changed: 198
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/` and the kitchen `work.md` sections this review owns
- Severity: bug | suggestion | nit — Status starts as open
- Apply the `tw-review-standards` **Evidence policy** and **Review rubric**
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the `## Results` and `### How to validate` record in the kitchen `work.md`
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
