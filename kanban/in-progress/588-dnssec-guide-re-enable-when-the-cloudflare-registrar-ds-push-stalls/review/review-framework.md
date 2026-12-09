# Review framework — task 588

**Date:** 2026-12-09
**Host task:** kanban/in-progress/588-dnssec-guide-re-enable-when-the-cloudflare-registrar-ds-push-stalls/
**Diff scope:** branch `task/588-dnssec-guide-re-enable-when-the-cloudflare` vs merge-base `300208bf5e5bf61d2f632151db40cb5479a037eb` (master). Product files: `skills/tw-deploy/references/dns-aid-and-dnssec.md` and `kanban/done/575-002-dns-aid-and-dnssec-deployment-guide-and-arch-timewarp-work-operator-runbook/runbook-dns-aid.md`.
**Plan / brief:** The tw-deploy DNSSEC guide and the 575-002 `arch.timewarp.work` runbook must stop promising that Cloudflare Registrar always publishes the DS. Both must document stall detection (`cf dns dnssec get` still `pending` and RDAP `secureDNS.delegationSigned` `false`, RDAP beside the DoH checks), the about-an-hour Cancel Setup and re-enable remedy, the cancel-only-while-unsigned safety rule, and a Cloudflare support ticket (TLD, RDAP result, DS) if the re-enable also stalls. `dev lint-skills` is the recorded gate.
**Effort:** 2 (by-diff, 201 lines). Roster axes: general only.
**Reviewer roster:** general
**Session IDs:** review grok `01a25a2c-d713-7242-8187-566585d3100c` (ganda session 1574551, 2026-12-09). Implementer session `ee71df57-448f-459c-9880-44f76f3f093f` (from task.md).

## Budget (by-diff)

- Lines changed: 201
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/` and the task kitchen fields this review owns
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
