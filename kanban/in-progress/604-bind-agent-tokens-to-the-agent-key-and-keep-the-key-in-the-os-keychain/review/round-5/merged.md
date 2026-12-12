# Round 5 — merged findings
**Date:** 2026-12-12
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 5 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 0 | 3 | 0 |

## Issues

M1–M10 carry forward as fixed from rounds 1–4. M11 was re-verified on the fix delta `54a2fa931`; the details are in `general.md`, section *Prior IDs*. This round raises no new findings.

### M11 — Severity: bug — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/agent-links/agent-link-onboarding-prompt.cs:80 (helper), :191 and :229 (calls)
- Description: The agent-link onboarding recipe sent bound agent tokens with no DPoP proof, so link onboarding failed with 401 (round 4).
- Source: general (round 4)
- Disposition notes: re-verified in round 5. `dpop_proof` builds the JWK from the SPKI point, the `dpop+jwt`/ES256 header, and the `jti`/`htm`/`htu`/`iat`/`ath` claims, which match `DPoPProof`. It converts the DER signature to raw `r‖s` with zero-strip and left-pad, so short and 33-byte integers both work. Both bearer calls send `DPoP: $dpop`. The prose and the Design region name the proof and `/auth.md`. The prompt test requires one proof per bearer call. `## Results` records the prompt test at 1 of 1 and 20 of 20 extracted-helper proofs passing `DPoPProof.Validate`.

## Duplicates / conflicts

- None.

## Evidence

No screenshots were listed under `evidence/` for this review, so none were viewed. The delta changes the recipe text the Agent links page shows, and no page layout.
