# Review framework — task 575-008

**Date:** 2026-12-11
**Host task:** kanban/in-progress/575-008-agentic-checkout-primitive-for-ucp-and-acp-commerce-protocols/
**Diff scope:** branch `task/575-008-agentic-checkout-primitive-for-ucp-and-acp` vs `master` (6 commits, 47 files, about 3322 insertions). Review covers that range. The worktree has no staged or unstaged product edits.
**Plan / brief:** Agentic checkout for digital offers, with UCP and ACP adapters and discovery registration. Goal restatement is in `task.md`.
**Effort:** 3 (by-diff, 3398 lines). Roster axis is general only.
**Reviewer roster:** general
**Session IDs:** review oracle grok 4.7, session 01a26586-1d4e-70b1-94f0-b938afeacf5e (2026-12-11). Implementer session is on `task.md`.

## Budget (by-diff)

- Lines changed: 157
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`

## Targeted checks this round

Round 1: no build, test, audit, or git hook. Two public spec documents were fetched to check a suspected UCP conformance bug: `https://ucp.dev/specification/overview/` (authority binding) and `https://ucp.dev/2026-08-25/schemas/shopping/checkout.json` plus `https://ucp.dev/2026-08-25/schemas/ucp.json` (checkout response `ucp.payment_handlers`). The checkout REST binding page was fetched for the profile example.

## Round 2

**Date:** 2026-12-11
**Diff scope:** fix delta `ec7b0e152..baf993a36` (the six product files in that commit) and the kitchen `## Results` update. The whole-branch range above is round 1 only.
**Effort:** 2 (by-diff, 347 lines). Roster: general. Turn cap: 120.
**Session IDs:** review oracle grok 4.7, session 01a26594-d1fe-77b2-9258-b13dc0720ad9 (2026-12-11).
**Targeted check:** no build, test, audit, or git hook. Fetched `https://ucp.dev/2026-08-25/schemas/ucp.json`, `https://ucp.dev/2026-08-25/schemas/payment_handler.json`, `https://ucp.dev/2026-08-25/schemas/shopping/checkout.json`, and `https://ucp.dev/specification/shopping/checkout/rest/` to check whether the added `payment_handlers` value satisfies `response_schema`. Round 2 budget was 347 lines, effort 2, turn cap 120. Round 1 was 3398 lines, effort 3, turn cap 200. The budget block above is round 3.

## Round 3

**Date:** 2026-12-11
**Diff scope:** fix delta `baf993a36..b13336524` (the three product files in that commit) and the kitchen `## Results` update. The ranges above are rounds 1 and 2 only.
**Effort:** 1 (by-diff, 157 lines). Roster: general. Turn cap: 80.
**Session IDs:** review oracle grok 4.7, session 01a2659f-4c2c-7390-b42f-b575caf06045 (2026-12-11).
**Targeted check:** no build, test, audit, or git hook. Fetched `https://ucp.dev/2026-08-25/schemas/ucp.json` and `https://ucp.dev/2026-08-25/schemas/payment_handler.json` to check that handler `version` `2026-08-25` matches the entity pattern and that `config.x402_version` is allowed.
