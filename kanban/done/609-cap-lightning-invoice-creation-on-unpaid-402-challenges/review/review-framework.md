# Review framework — task 609

**Date:** 2026-12-14
**Host task:** kanban/in-progress/609-cap-lightning-invoice-creation-on-unpaid-402-challenges/
**Diff scope:** branch `task/609-cap-lightning-invoice-creation-on-unpaid-402` vs merge-base `8de8f075` (master). Product diff: abuse options, validator, shared `ClientKey`, `LightningInvoiceLimiter`, web-server payment registration and `appsettings.json`, `LightningChargeMethod` Design note, tip lightning cap tests, and `lightning-invoice-limiter-tests.cs`.
**Plan / brief:** Cap Lightning `make_invoice` on unpaid 402s with `AbuseRateLimitOptions:LightningInvoice` (5 per 60 s per remote IP, 4 in flight, no queue). A denial leaves `lightning` off that 402. Paying retries and `x-payment-info` do not create invoices.
**Effort:** 2 (general only; by-diff budget)
**Reviewer roster:** general
**Session IDs:** grok session `01a2719e-a319-7aa1-94fd-2798f6e086f4` (review). Implementer session `2d671471-2154-4937-8947-ffd5b021a46a` (claude).

## Budget (by-diff)

- Lines changed: 722
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
