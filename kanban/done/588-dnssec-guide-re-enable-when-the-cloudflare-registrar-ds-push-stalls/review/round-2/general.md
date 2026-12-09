# Round 2 — general
**Date:** 2026-12-09
**Scope reviewed:** Delta since round 1 (`5ef06ff0b` .. `HEAD`), product commit `9769e34bd`. Safety paragraphs in `skills/tw-deploy/references/dns-aid-and-dnssec.md` and `kanban/done/575-002-dns-aid-and-dnssec-deployment-guide-and-arch-timewarp-work-operator-runbook/runbook-dns-aid.md`, read with the surrounding stall, verify, and rollback sections. Checked against the task requirements and `## Goal (implementer restatement)`.

## Summary

M1 is fixed. Both safety paragraphs keep cancel-only-while-`delegationSigned` is false, say a Cloudflare Registrar cancel leaves the zone signed while the `DS` is withdrawn, name SERVFAIL as a re-enable whose key tag changed while the parent still holds the old `DS`, and tell the operator to wait for `cf dns dnssec get` to show `active` instead of the parent `DS` TTL. The `DS` TTL remains only as why a resolver can still lack `AD`. The runbook points at its rollback, which still says Cloudflare Registrar removes the `DS` first and reserves the signature-removal SERVFAIL for another registrar. The implementer restatement matches the original requirements (no misread). `## Results` records the fix-pass `./bin/dev build` (0 warnings) and `./bin/dev lint-skills` (17 passed), and `### How to validate` now expects the corrected safety wording. Those gates were not re-run. The fix delta adds no new defect.

## Issues

<!-- None. M1 is carried as fixed in merged.md. -->
