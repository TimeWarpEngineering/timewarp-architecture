# Review framework — task 617

**Date:** 2026-12-15
**Host task:** kanban/in-progress/617-remove-ask-dictation-and-the-x-ai-speech-to-text-relay/
**Diff scope:** branch `task/617-remove-ask-dictation-and-the-x-ai-speech-to-text` vs `master` (4 commits; product diff is the dictation deletion)
**Plan / brief:** Remove Ask dictation and the xAI speech-to-text relay end to end. Keep Ask chat (send, stream, tool approval), chat targets, and model listing.
**Effort:** 3
**Reviewer roster:** general
**Session IDs:** grok review session 01a2781d-11ea-7c53-8eae-551b7cd6571c

## Budget (by-diff)

- Lines changed: 84
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Apply the `tw-review-standards` **Evidence policy** and **Review rubric**
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`

## Round 2

**Date:** 2026-12-15
**Diff scope:** delta since round 1 (kitchen commits `eb1e9c292` and `79aacede1`). Product tree unchanged since `4096172a6`.
**Effort:** 1 (general), the by-diff budget above
**Reviewer roster:** general
**Session IDs:** not supplied to this oracle
