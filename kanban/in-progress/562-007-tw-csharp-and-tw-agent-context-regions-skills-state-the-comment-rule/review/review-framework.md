# Review framework

## Budget (by-diff)

- Lines changed: 230
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Scope

**Date:** 2026-12-03
**Host task:** kanban/in-progress/562-007-tw-csharp-and-tw-agent-context-regions-skills-state-the-comment-rule/
**Diff scope:** branch `task/562-007-tw-csharp-and-tw-agent-context-regions-skills` vs `master` (merge base), commits a6a7b272b..c5c6ed8ea. Product files: `skills/tw-csharp/SKILL.md`, `skills/tw-agent-context-regions/SKILL.md`, `Directory.Packages.props` (audit `--fix` pin bump).
**Plan / brief:** task.md Requirements and `## Goal (implementer restatement)`.
**Effort:** 2 (by-diff budget), roster axis general
**Reviewer roster:** general (claude, review oracle)
**Session IDs:** review oracle, Claude Code headless (claude-opus-5-5), 2026-12-03

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit. Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading
  the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to
  the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the
  command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
