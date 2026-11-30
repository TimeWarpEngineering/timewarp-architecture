# Review framework

## Budget (by-diff)

- Lines changed: 163
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

## Scope

**Date:** 2026-11-30
**Host task:** kanban/in-progress/546-retarget-classify-ci-group-pack-only-and-skill-lint-runs-on-from-twe-001-wslc-to-self-hosted-linux/
**Diff scope:** branch `task/546-retarget-classify-ci-group-pack-only-and-skill` vs `master` (`git diff master...HEAD`): `.github/workflows/workflow.yml` plus the kanban move of `task.md`
**Plan / brief:** retarget the `classify`, `ci-group`, `pack-only`, and `skill-lint` `runs-on` label lists from `["self-hosted", "twe-001", "wslc"]` to `["self-hosted", "linux"]`; keep the guards and fallback; update comments
**Effort:** 1 (general only)
**Reviewer roster:** general
**Session IDs:** review oracle claude (claude-opus-5-5), session id not exposed in print mode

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
