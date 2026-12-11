# Review framework — task 575-008

**Date:** 2026-12-11
**Host task:** kanban/in-progress/575-008-agentic-checkout-primitive-for-ucp-and-acp-commerce-protocols/
**Diff scope:** branch `task/575-008-agentic-checkout-primitive-for-ucp-and-acp` vs `master` (6 commits, 47 files, about 3322 insertions). Review covers that range. The worktree has no staged or unstaged product edits.
**Plan / brief:** Agentic checkout for digital offers, with UCP and ACP adapters and discovery registration. Goal restatement is in `task.md`.
**Effort:** 3 (by-diff, 3398 lines). Roster axis is general only.
**Reviewer roster:** general
**Session IDs:** review oracle grok 4.7, session 01a26586-1d4e-70b1-94f0-b938afeacf5e (2026-12-11). Implementer session is on `task.md`.

## Budget (by-diff)

- Lines changed: 3398
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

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

No build, test, audit, or git hook. Two public spec documents were fetched to check a suspected UCP conformance bug: `https://ucp.dev/specification/overview/` (authority binding) and `https://ucp.dev/2026-08-25/schemas/shopping/checkout.json` plus `https://ucp.dev/2026-08-25/schemas/ucp.json` (checkout response `ucp.payment_handlers`). The checkout REST binding page was fetched for the profile example.
