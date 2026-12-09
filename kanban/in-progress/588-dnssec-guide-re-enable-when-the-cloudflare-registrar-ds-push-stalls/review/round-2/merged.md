# Round 2 — merged findings
**Date:** 2026-12-09
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Resolved prior

### M1 — Severity: bug — Status: fixed
- File: skills/tw-deploy/references/dns-aid-and-dnssec.md:64 and kanban/done/575-002-dns-aid-and-dnssec-deployment-guide-and-arch-timewarp-work-operator-runbook/runbook-dns-aid.md:83
- Description: Round 1: the safety paragraphs said Cancel Setup removes the zone's signatures, and that `pending` with a `DS` present is a wait for the parent `DS` TTL. Re-read on this round: both paragraphs now say a Cloudflare Registrar cancel keeps the signatures while the `DS` is withdrawn, name the SERVFAIL case as a re-enable with a new key tag against the old `DS`, say to wait until `cf dns dnssec get` shows `active` and not to cancel, and keep the `DS` TTL only as why a resolver can still lack `AD`. The runbook sentence points at the rollback (lines 167–170), which still says `cf dns dnssec edit --status disabled` on Cloudflare Registrar removes the `DS` first.
- Suggestion: None remaining.
- Source: general
- Disposition notes: verified fixed in `9769e34bd`. No regression on the fix delta.

## Issues

None new.

## Duplicates / conflicts

- One reviewer. Nothing to collapse.

## Evidence

No screenshots were listed for this review. The task folder has no `evidence/` images. None were viewed.

The two operator pages were read in full and judged as procedures, not from the diff alone.

- `skills/tw-deploy/references/dns-aid-and-dnssec.md` — title "DNS-AID and DNSSEC for a deployed host" matches the page. The stall subsection sits under step 1, "Turn on DNSSEC", headed "When the Cloudflare Registrar DS push stalls". Detection, the about-an-hour Cancel Setup / re-enable remedy, the corrected safety rule, and the support-ticket escalation are in that subsection. The RDAP command is repeated in step 3 beside the DoH checks. Copy no longer says cancelling removes signatures or that the operator should wait out the `DS` TTL.
- `kanban/done/575-002-dns-aid-and-dnssec-deployment-guide-and-arch-timewarp-work-operator-runbook/runbook-dns-aid.md` — title "Runbook: DNS-AID and DNSSEC for arch.timewarp.work" matches the page. "If it stays pending" is under step 1 and uses the `.work` RDAP host and the `timewarp.work` dashboard path. The same four requirements are numbered there. Step 3 places the RDAP command beside the DoH checks. The safety sentence agrees with the rollback section it points at.
