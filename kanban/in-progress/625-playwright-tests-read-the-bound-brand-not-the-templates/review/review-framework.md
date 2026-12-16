# Review framework

## Budget (by-diff)

- Lines changed: 430
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Scope

**Date:** 2026-12-17
**Host task:** kanban/in-progress/625-playwright-tests-read-the-bound-brand-not-the-templates/
**Diff scope:** branch `task/625-playwright-tests-read-the-bound-brand-not-the` vs `master` (commit 961529129 plus kitchen)
**Plan / brief:** `task.md` — Playwright and UI tests read the bound `BrandOptions`, a rebranded run proves it, `tw-brand` says no test edit is needed after a brand change.
**Effort:** 2
**Reviewer roster:** general
**Session IDs:** review oracle, Claude Code (claude-opus-5-5), 2026-12-17

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Apply the `tw-review-standards` **Evidence policy** and **Review rubric**
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading
  the diff and the `## Results` and `### How to validate` record in the kitchen `work.md`
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to
  the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the
  command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
