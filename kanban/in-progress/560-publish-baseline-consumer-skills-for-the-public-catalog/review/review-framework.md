# Review framework

## Budget (by-diff)

- Lines changed: 237
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Framework — task 560

**Date:** 2026-12-02
**Host task:** kanban/in-progress/560-publish-baseline-consumer-skills-for-the-public-catalog/
**Diff scope:** branch `task/560-publish-baseline-consumer-skills-for-the-public` vs `master` (`git diff master...HEAD`): five new skill directories under `skills/`, five `requiredSkillFiles` rows in `tools/dev-cli/services/template-smoke/template-smoke-generated-content.cs`, and the kitchen `task.md`.
**Plan / brief:** task.md Requirements and Consumer-scope edits; `## Goal (implementer restatement)`.
**Effort:** 3 (by-diff budget above); roster axis general only.
**Reviewer roster:** general (review oracle, claude-opus-5-5).
**Session IDs:** review oracle session not exposed to the oracle.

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
