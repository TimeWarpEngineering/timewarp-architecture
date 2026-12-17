# Review framework — task 309

**Date:** 2026-12-17
**Host task:** kanban/in-progress/309-bring-x402-pay-per-call-into-timewarp-architecture/
**Diff scope:** branch `task/309-bring-x402-pay-per-call-into-timewarp-architecture` vs `master` (three-dot). 39 files, +2228/−96. Product commits `47b9ae170` through `642ca3305`. This `review/` tree is the review trail, not product code.
**Plan / brief:** `task.md` — Lightning over x402 on the existing NWC client, Bazaar on paid challenges starting with the tip, Cardano and settle-notify decisions, the api-server metering seam, the Sepolia walkthrough, the State.Plus decision, and software 019 named in Results.
**Effort:** 3 (general only)
**Reviewer roster:** general
**Session IDs:** implementer session `fdb570a9-09ad-4feb-9297-77bbebc26c3b`; review oracle is this ganda task-work review node (Grok, tw-implementation-review), 2026-12-17

## Budget (by-diff)

- Lines changed: 2324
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
