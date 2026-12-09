# Round 1 — merged findings
**Date:** 2026-12-09
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: skills/tw-deploy/references/dns-aid-and-dnssec.md:64 and kanban/done/575-002-dns-aid-and-dnssec-deployment-guide-and-arch-timewarp-work-operator-runbook/runbook-dns-aid.md:83
- Description: The safety paragraph says that once a DS is at the registry, Cancel Setup removes the zone's signatures while the parent still expects them, so validating resolvers SERVFAIL, and that `pending` in that state is a cache delay whose wait is the parent DS TTL. Cloudflare's DNSSEC states (https://developers.cloudflare.com/dns/dnssec/dnssec-states/, read 2026-12-09) say disable does not stop signing: `pending-disabled` and `disabled` still serve RRSIG, NSEC, and DNSKEY, and CDS/CDNSKEY are set to zero so the registrar removes the DS. Cloudflare blocks deleting DNSSEC records until the zone is `disabled`, so a published DS cannot outlive the signatures. The runbook rollback (lines 164–167) already says `cf dns dnssec edit --status disabled` on Cloudflare Registrar removes the DS first. The new sentences contradict that. `pending` means Cloudflare has not yet observed the DS at the registrar; once RDAP shows `delegationSigned` true, that observation is not gated on the parent DS TTL. Waiting out that TTL (Cloudflare's rollback note puts the usual range at 24–48 hours) is the delay this task tells the operator not to sit through. Keep the required rule: cancel only while RDAP shows `delegationSigned` false. The real SERVFAIL case once a DS is published is a re-enable whose key tag changed (the new text already says the key tag can change) while the parent still has the old DS.
- Suggestion: In both files, keep the cancel-only-while-unsigned rule and the SERVFAIL warning. Replace "removes the zone's signatures" with the key-tag mismatch, and say disable on Cloudflare Registrar leaves the zone signed while the DS is withdrawn (the rollback paragraph). Replace "wait for the DS TTL" with "wait until `cf dns dnssec get` shows `active`; do not cancel." Keep the DS TTL only as the reason a resolver can still lack `AD` after the registry has the DS.
- Source: general
- Disposition notes: fixed in the fix pass. Both safety paragraphs now keep the cancel-only-while-unsigned rule, say cancelling on Cloudflare Registrar keeps the zone signed while the `DS` is withdrawn, name the SERVFAIL case as a re-enable with a new key tag against the old `DS`, say to wait for `active` (not the `DS` TTL) with a `DS` present, and keep the `DS` TTL only as why a resolver can still lack `AD`.

## Duplicates / conflicts

- One reviewer. Nothing to collapse.

## Evidence

No screenshots were listed for this review. The task folder has no `evidence/` images. None were viewed. The two operator pages were read in full and judged as procedures: the stall subsection is under step 1 in both, the RDAP command is in the step 3 verify block beside the DoH checks, and the detection, remedy, safety rule, and escalation the task requires are all present. The defect is the safety paragraph's mechanism and wait, not missing sections or placement.
