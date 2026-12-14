# Round 1 — general
**Date:** 2026-12-14
**Scope reviewed:** branch `task/612-make-isitagentready-detect-mpp-payment-discovery` vs `master`, checked against `## Goal (implementer restatement)` and the original task.

## Summary

`OpenApiMppPaymentInfo.PaymentInfo` writes one `MppOffer` as the single-offer shorthand (`ToJsonObject` members directly on `x-payment-info`) and two or more as `{offers: [...]}` with no sibling members. That matches draft-payment-discovery-01 Appendix D (`oneOf`, `additionalProperties: false` on both branches; `amount` required and either null or `^(0|[1-9][0-9]*)$`). The same type's document transformer, registered from `OpenApiPaymentResponses.Register`, moves paths that already carry `x-payment-info` to the front of `paths` and, when `MppDiscoveryOptions.Categories` is non-empty, writes top-level `x-service-info`. An empty list emits nothing. Categories are validated on start (at most 5, lowercase hyphenated tokens). Development sets `["developer-tools"]`; the base `appsettings.json` sets `[]`. Offers still come from `MppRail.GetOffers` and the payment options.

The shape decision is in the generator Design region: a shorthand holds one offer, so a multi-method operation stays in the `offers` form, and a mixed object is forbidden by the schema. `submit-tip-mpp-tests.cs` pins the one-method shorthand (no `offers` key, `evm`, currency, member subset). `submit-tip-lightning-tests.cs` pins `{offers: [evm, lightning]}` and nothing else on the tip. `agent-readiness-commerce-tests.cs` pins the Development shorthand on `GET /api/tip`, draft-01 shape on every `x-payment-info`, payable paths as a prefix, and `x-service-info.categories` = `["developer-tools"]`. Later document transformers (`OpenApiRootTags`, the document checks, the agent reviewer guide) do not replace `paths`, so the reorder stays last among path mutations. `OpenApiDiscoveryCoverage` adds the tip alias before this transformer, so a payable alias is included in the prefix.

`## Results` and `### How to validate` record `./bin/dev build` (0 warnings, 0 errors) and the targeted runs of the two tip runfiles (5/5 and 5/5), `agent-readiness-commerce-tests.cs` (26/26), and `open-api-payment-responses-tests.cs` after `Register` changed. `./bin/dev deps check` is recorded as not run because no package reference changed. The operator re-scan step is present, including the live-host risk that the tip stays in the `offers` form when lightning is on and the only shorthand operation is `evm`. Build, test, and audit were not re-run.

The task says to fix causes 1 and 2 together. The restatement's acceptance list specifies the draft-01 shape, payable paths first, and `x-service-info`, and it leaves cause 2 (the scanner method list has no `evm`) unnamed. That mismatch is a misread under `## Learnings`. The code follows the requirements that can be met together: the method id stays the 402 challenge's `evm`, a multi-method operation keeps every method, and the document stays valid under Appendix D. Cause 2 remains the scanner-side limit Results already state. It is not a finding.

## Issues

No issues.
