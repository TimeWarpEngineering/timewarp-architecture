# Review framework — task 635

**Date:** 2026-12-18
**Host task:** kanban/in-progress/635-ai-not-configured-is-a-setup-row-and-the-assistant-can-be-turned-off/
**Diff scope:** branch `task/635-ai-not-configured-is-a-setup-row-and-the-assistant` vs `master` (4 commits; product diff plus kitchen). Untracked kitchen files under `review/` are this review.
**Plan / brief:** `task.md` — AI not configured is a Setup row, and the in-app assistant can be turned off at runtime. No template flag.
**Effort:** 3 (general only)
**Reviewer roster:** general
**Session IDs:** implementer session 5a8c6759-629a-4cb3-8438-ddb97f8570f9; review oracle, this session

## Budget (by-diff)

- Lines changed: 2746
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Apply the `tw-review-standards` **Evidence policy** and **Review rubric**
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the `## Results` and `### How to validate` record in the kitchen `work.md`
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`

## Round 2

**Date:** 2026-12-18
**Diff scope:** delta since round 1 (`45c617a33..HEAD`): `d6bf31df2` updates `tests/container-apps/web/web-server-integration-tests/features/settings/site-settings-endpoint-tests.cs` and the kitchen `work.md` note for CI integration run 50210749026; `17960582a` adds the fix-pass session line. Product tree outside that test file is unchanged.
**Effort:** 1 (general only)
**Reviewer roster:** general
**Session ID:** 01a28718-5850-7392-8fd0-9ed6ac7b4ff5
**Turn cap:** 80
**Screenshots judged:** `evidence/time-warp-page-assistant-off.png`, `evidence/admin-ai.png`, `evidence/agent-ask-admin.png`
