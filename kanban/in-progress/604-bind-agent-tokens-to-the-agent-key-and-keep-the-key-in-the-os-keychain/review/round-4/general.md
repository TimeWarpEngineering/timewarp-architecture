# Round 4 — general
**Date:** 2026-12-12
**Scope reviewed:** fix delta `a9a6b43bf` (round-3 fix pass for M9 and M10) and kanban commit `f83bc763d`; re-verify M9 and M10; scan for other agent-token callers that the round-3 sweep missed.

## Summary

The fix delta is small and correct. `CheckoutAgentKey.CreateDPoPProof` signs a proof with the same P-256 key that registered the agent, with `htu` from `DPoPProof.Htu` over the request's absolute URI, and `credit-pack-checkout-tests.cs` sends it beside the bearer on every agent request. The two agent-facing strings now name the DPoP proof and `/auth.md`. `## Results` records the build, the two runfiles (4/4 and 10/10), and the How-to-validate smoke now lists both files. M9 and M10 are fixed.

The round-3 sweep covered only test runfiles. One shipped agent client was missed: the agent-link onboarding recipe that the Agent links page hands a person to paste to their agent. It still calls two agent-token routes with a bare bearer and no DPoP proof, so it fails with 401 now that every agent token is bound. That is a new bug (M11).

## Prior IDs

- M1–M8: not touched by this delta; still fixed (round 3 re-checked them on the merged handlers).
- M9: fixed. `agentic-checkout-world-tests.cs:100` signs the proof; `credit-pack-checkout-tests.cs:341-348` adds `DPoP` when a key is passed; all four call sites pass the `Agent` record. Results: 4 of 4 pass.
- M10: fixed. `checkout-service-application.cs:161` and `digital-offer-catalog-application.cs:40` name the DPoP proof header and `/auth.md`.

## Issues

### Issue 1 — Severity: bug
- File: source/container-apps/web/projects/web-spa/features/agent-links/agent-link-onboarding-prompt.cs:160 (also :195, :200, and the Design region at :25)
- Description: `AgentLinkOnboardingPrompt.Build` is the shipped client recipe (task 428) that the Agent links page gives a person to paste to their shell-capable agent. The first block POSTs the agent-link request with `-H "Authorization: Bearer $access"` and no `DPoP` header (line 160), and the second block GETs the human-ux route the same way (line 195). Both routes are `AuthenticationSchemes = AuthenticationSchemeNames.AgentToken` (`request-agent-human-link-contracts.cs:22`, `get-human-ux-contracts.cs:17`). After this task, `agent-token-authentication-scheme-server.cs` fails any bound token without a proof (`AuthenticateResult.Fail("Invalid DPoP proof.")`, line 141), and every agent token is bound. So `curl -fsS` gets 401, `set -euo pipefail` aborts the script, and no agent can complete the link onboarding. The closing paragraph (line 200) also tells the agent to call operations with `Authorization: Bearer` only, which is the same copy problem as M10. The prompt test (`tests/container-apps/web/web-spa-integration-tests/features/agent-links/agent-link-onboarding-prompt-tests.cs:103`) pins `Authorization: Bearer` and never checks for a proof, so nothing caught it. The round-3 fix pass swept only `-tests.cs` runfiles and `tests/`, and the recorded runs did not include web-spa-integration-tests. Found by reading; no command run.
- Suggestion: Make the recipe sign a DPoP proof per call with openssl: derive the public JWK (`x`, `y`) from the saved key, build the `dpop+jwt` header and the `htm`, `htu`, `iat`, `jti`, `ath` claims, sign with `openssl dgst -sha256 -sign`, and convert the DER signature to raw 64-byte `r||s` for ES256. Send it as the `DPoP` header beside the bearer on both calls. Name the proof in the closing paragraph and in the Design region, and point to `/auth.md`. Extend the prompt test to require the `DPoP` header on both calls. If an executed run of the recipe against the test host is practical, record it in `## Results`; otherwise record the openssl output checked by hand against `DPoPProof` validation.
- Status: open
