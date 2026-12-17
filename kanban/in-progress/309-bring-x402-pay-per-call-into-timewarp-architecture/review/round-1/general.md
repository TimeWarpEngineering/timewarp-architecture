# Round 1 — general
**Date:** 2026-12-17
**Scope reviewed:** branch `task/309-bring-x402-pay-per-call-into-timewarp-architecture` vs `master` (three-dot), and the code it reaches. Rubric: `tw-review-standards` Evidence policy and Review rubric.

## Summary

The change adds Lightning over x402 on the existing NWC client, puts the x402 Bazaar declaration on the tip's 402, and replaces api-server's logging pipeline behavior with a metering seam. Cardano, settle-notify, and State.Plus are recorded as decisions, and the Sepolia walkthrough is a maintainer guide. The implementer restatement matches the task: software 019 is named in Results, which the task allows in place of a handoff into that repo, and the metering file rename is called out as a spec correction rather than a dropped requirement. No misread.

I traced the unpaid and paid paths in `PaymentGate`, `LightningExactScheme`, and `TipPaymentMapper`, the Bazaar shape against `@x402/extensions/bazaar` (`createQueryDiscoveryExtension`, `createBodyDiscoveryExtension`, and method narrowing), and the metering behavior against its tests and registration. The recorded Results cover `./bin/dev build` (0/0), the tip, meter, and timewarp-402 tests named in How to validate, and a clean `ganda repo audit` after a NoWarn line was removed. Those gates were not re-run. No product defect showed up.

## Issues

<!-- None. -->
