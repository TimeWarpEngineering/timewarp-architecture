# Review framework — task 588

**Date:** 2026-12-09
**Host task:** kanban/in-progress/588-dnssec-guide-re-enable-when-the-cloudflare-registrar-ds-push-stalls/
**Diff scope:** Round 2 reviews the delta since round 1 landed (`5ef06ff0b`), product commit `9769e34bd`. Product files, safety paragraphs only: `skills/tw-deploy/references/dns-aid-and-dnssec.md` and `kanban/done/575-002-dns-aid-and-dnssec-deployment-guide-and-arch-timewarp-work-operator-runbook/runbook-dns-aid.md`. Round 1 scope was the branch vs merge-base `300208bf5e5bf61d2f632151db40cb5479a037eb`.
**Plan / brief:** The tw-deploy DNSSEC guide and the 575-002 `arch.timewarp.work` runbook must stop promising that Cloudflare Registrar always publishes the DS. Both must document stall detection (`cf dns dnssec get` still `pending` and RDAP `secureDNS.delegationSigned` `false`, RDAP beside the DoH checks), the about-an-hour Cancel Setup and re-enable remedy, the cancel-only-while-unsigned safety rule, and a Cloudflare support ticket (TLD, RDAP result, DS) if the re-enable also stalls. `dev lint-skills` is the recorded gate. Round 2 re-checks M1 against that rule and the Cloudflare DNSSEC state machine.
**Effort:** Round 2 is 1 (by-diff, 121 lines), roster general. Round 1 was effort 2 (201 lines), roster general.
**Reviewer roster:** general
**Session IDs:** Round 1 review grok `01a25a2c-d713-7242-8187-566585d3100c` (ganda session 1574551, 2026-12-09). Implementer `ee71df57-448f-459c-9880-44f76f3f093f`. Fix pass `1a0f6fb0-e1fb-4e8c-ac5c-fb8c5f831810`. Round 2 review grok `01a25a37-24cb-7512-baa0-b3b01589b2c0` (2026-12-09).

## Budget (by-diff)

Round 2 (this review):

- Lines changed: 121
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

Round 1 (frozen): 201 lines, effort 2, general, turn cap 120.

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/` and the task kitchen fields this review owns
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
