# Review framework

## Budget (by-diff)

- Lines changed: 157
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

# Review framework — task 562-001

**Date:** 2026-12-03
**Host task:** kanban/in-progress/562-001-stop-requiring-xml-docs-on-packable-projects-reserve-twa0053-and-twa0054/
**Diff scope:** branch `task/562-001-stop-requiring-xml-docs-on-packable-projects` vs `master` (commit 04a5d12fd; product files `Directory.Build.props`, `Directory.Build.targets`, `source/foundation/Directory.Build.props`, convention-analyzer `AnalyzerReleases.Unshipped.md`)
**Plan / brief:** silence CS1591 on every project, keep `GenerateDocumentationFile` on for IDE0005, reserve TWA0053/TWA0054 and set next free id TWA0055
**Effort:** 1 (general only)
**Reviewer roster:** general
**Session IDs:** review oracle Claude Code (claude-opus-5-5), headless ganda task work

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading
  the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to
  the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the
  command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
