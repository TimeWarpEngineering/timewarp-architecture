# Round 3 — merged findings
**Date:** 2026-12-12
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 4 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 0 | 3 | 0 |

## Issues

Round 2 IDs M1–M8 carry forward as fixed. They were re-checked on the merged handlers; see `general.md`, section *Prior IDs*. This round adds M9 and M10, both from the origin/master merge `347be4600`.

### M9 — Severity: bug — Status: fixed
- File: source/container-apps/web/features/agentic-checkout/credit-pack-checkout-tests.cs:323
- Description: The credit-pack checkout test arrived with the master merge. It sends agent tokens as a bare `Authorization: Bearer` with no DPoP proof. The checkout buyer context authenticates through the agent-token scheme, which now requires DPoP, so the buyer is null and the request is 401. 3 of the 4 cases fail. The targeted check `./bin/dev test source/container-apps/web/features/agentic-checkout/credit-pack-checkout-tests.cs` gave 1 passed and 3 failed, and the handler logged `Invalid DPoP proof.`. The merge-pass `## Results` did not run this co-located runfile.
- Suggestion: Sign a DPoP proof per request with the registered agent key, as `invoke-metered-capability-tests.cs` does. Rerun this file and `agentic-checkout-tests.cs`. Search the co-located `source/**/*-tests.cs` runfiles for other agent-token callers. Record the runs in `## Results`.
- Source: general
- Disposition notes: fixed in the round-3 fix pass. `CheckoutAgentKey.CreateDPoPProof` (agentic-checkout-world-tests.cs) signs a proof per request, and the test's `SendAsync` adds it beside the bearer. `credit-pack-checkout-tests.cs` 4/4 and `agentic-checkout-tests.cs` 10/10 pass. No other co-located runfile sends an unbound agent bearer.

### M10 — Severity: suggestion — Status: fixed
- File: source/container-apps/web/features/agentic-checkout/checkout-service-application.cs:161; source/container-apps/web/features/agentic-checkout/digital-offer-catalog-application.cs:40
- Description: The agent-facing `agent_bearer_required` problem detail and the credit-pack offer description tell agents to send only `Authorization: Bearer`. Every agent token is now bound, so following that copy still gets 401.
- Suggestion: Name the DPoP proof next to the bearer in both strings, and point to `/auth.md`.
- Source: general
- Disposition notes: fixed in the round-3 fix pass. Both strings now name the DPoP proof header signed by the agent key and point to `/auth.md`.

## Duplicates / conflicts

- None.

## Evidence

No screenshots were listed under `evidence/` for this review, so none were viewed. The change has no page UI.
