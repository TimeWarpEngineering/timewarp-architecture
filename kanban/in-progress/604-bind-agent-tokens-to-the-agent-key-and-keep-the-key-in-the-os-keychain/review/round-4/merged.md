# Round 4 — merged findings
**Date:** 2026-12-12
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 5 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 0 | 3 | 0 |

## Issues

Round 3 IDs M1–M10 carry forward as fixed. M9 and M10 were re-verified on the fix delta `a9a6b43bf`; see `general.md`, section *Prior IDs*. This round adds M11.

### M9 — Severity: bug — Status: fixed
- File: source/container-apps/web/features/agentic-checkout/credit-pack-checkout-tests.cs:341
- Description: The credit-pack checkout test sent bound agent tokens with no DPoP proof (round 3).
- Source: general (round 3)
- Disposition notes: re-verified in round 4. `CheckoutAgentKey.CreateDPoPProof` signs a per-request proof and `SendAsync` adds it on every agent call. Results record 4 of 4 passing.

### M10 — Severity: suggestion — Status: fixed
- File: source/container-apps/web/features/agentic-checkout/checkout-service-application.cs:161; source/container-apps/web/features/agentic-checkout/digital-offer-catalog-application.cs:40
- Description: Agent-facing checkout copy named only `Authorization: Bearer` (round 3).
- Source: general (round 3)
- Disposition notes: re-verified in round 4. Both strings name the DPoP proof header and `/auth.md`.

### M11 — Severity: bug — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/agent-links/agent-link-onboarding-prompt.cs:160 (also :195, :200, Design region :25)
- Description: The agent-link onboarding recipe (the shipped client the Agent links page gives a person to paste to their agent) POSTs the link request and GETs the human-ux route with a bare `Authorization: Bearer` and no `DPoP` header. Both routes use the agent-token scheme, which now fails any bound token without a proof, and every agent token is bound. Each call is 401, `curl -fsS` fails, and the script aborts, so no agent can finish link onboarding. The closing paragraph tells agents to call operations with the bearer only. The prompt test pins `Authorization: Bearer` and does not check for a proof, and the round-3 sweep covered only test runfiles.
- Suggestion: Sign a DPoP proof per call in the recipe with openssl (JWK from the saved key, `dpop+jwt` header, `htm`/`htu`/`iat`/`jti`/`ath`, DER signature converted to raw `r||s`), send it beside the bearer on both calls, name the proof in the closing paragraph and the Design region with a pointer to `/auth.md`, and make the prompt test require the `DPoP` header. Record how the recipe's proof was checked in `## Results`.
- Source: general
- Disposition notes: fixed in implement-fix-3. A `dpop_proof` helper in the recipe's shared `Helpers` signs a proof per call with openssl (JWK x/y from the last 64 bytes of the SPKI point, `dpop+jwt`/ES256 header, `jti`/`htm`/`htu`/`iat`/`ath` claims, DER signature split with `openssl asn1parse` and left-padded to raw `r||s`). Both bearer calls send `DPoP: $dpop`. The intro, the second-block paragraph, the closing paragraph, and the Design region name the proof and point to `/auth.md`. The prompt test requires one proof and one `DPoP` header per bearer call. The extracted helper's proofs passed `DPoPProof.Validate` 20 of 20; see `## Results`.

## Duplicates / conflicts

- None. M11 is the same class as M9/M10 (an agent-token caller not updated for binding) but a different file and a shipped client, so it gets its own id.

## Evidence

No screenshots were listed under `evidence/` for this review, so none were viewed. The change has no page UI in this delta.
