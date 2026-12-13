# Round 1 — merged findings
**Date:** 2026-12-13
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

<!-- None. -->

## Duplicates / conflicts

- One reviewer (general). Nothing to collapse.

## Evidence

No screenshots were listed in the review prompt, and the task kitchen has no `evidence/` files. The implementer's Results record says there is no UI change and no screenshot evidence. None were viewed.

## Goal check

`## Goal (implementer restatement)` matches the original task: `charge` only, own receive-only NWC client, local preimage check, consume-once, receipt reference is the payment hash, Lightning off when the connection is empty, a failed `make_invoice` keeps the other challenges, and `x-payment-info` lists the offer. No misread recorded under `## Learnings`.

The checkout exclusion (fixed sats price versus a per-session total) is an extra decision written in Results, the validator, and `llms.txt`. It does not contradict the options-gated host requirement.
