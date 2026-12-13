# Review framework — task 575-009

**Date:** 2026-12-13
**Host task:** kanban/in-progress/575-009-mpp-lightning-charge-method-with-own-alby-nwc-client/
**Diff scope:** branch `task/575-009-mpp-lightning-charge-method-with-own-alby-nwc` vs `master` (3 commits ahead; product diff plus the task move). Untracked kitchen writes from this review stay unstaged.
**Plan / brief:** Add MPP `lightning` (`charge`) beside `evm` on the 575-007 rail: a receive-only NIP-47 client to Alby Hub, a per-challenge BOLT11 invoice, local preimage verify, consume-once, receipt, host options, and `x-payment-info`.
**Effort:** 3
**Reviewer roster:** general
**Session IDs:** review oracle is this Grok walk (no separate vendor session id was supplied). Implementer session is on `task.md` (400dab89-d005-4ab9-98fb-d52233974ef4).

## Budget (by-diff)

- Lines changed: 4326
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

Effort 3 did not add specialist axes. The budget names general only, so round 1 is one general review.

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
