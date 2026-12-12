# Round 5 — general
**Date:** 2026-12-12
**Scope reviewed:** fix delta `54a2fa931` (round-4 fix pass for M11: `agent-link-onboarding-prompt.cs` and its prompt test) plus kanban commit `e59468add`. This is review round 3 of this walk. Its files are under `round-5/` because rounds 1–4 already exist.

## Summary

The fix adds a `dpop_proof` bash helper to the shared `Helpers` block of the Agent links onboarding recipe and calls it before both bearer calls: the link POST in block 1 and the human-ux GET in block 2. Each call now sends `DPoP: $dpop` beside the bearer. The intro, the block-2 paragraph, the closing paragraph, and the Design region name the proof and point to `/auth.md`. The prompt test counts one `dpop_proof` call and one `DPoP` header per bearer call and pins the proof's header and claim names. No new defects were found.

## Prior IDs

- **M11 (bug): fixed.** I checked the recipe against `DPoPProof` (`source/libraries/timewarp-identity/tokens/dpop-proof.cs`) and the web bearer handler:
  - JWK: `agent.spki` is the DER SPKI from `openssl pkey -pubout -outform DER`. For P-256 its last 65 bytes are `04‖x‖y`, so `tail -c 64 | head -c 32` gives x and `tail -c 32` gives y.
  - Header: `typ` is `dpop+jwt` and `alg` is `ES256`, matching `JwtType` and `Algorithm`.
  - Claims: `htm` is the contract verb, upper-cased by `HttpMethod<T>()`, so it passes the case-sensitive compare (M7). `htu` is `$BASE/<route>` with no query. That is the same URL curl calls, and it matches `Htu(Uri)` = `GetLeftPart(UriPartial.Path)` over `PublicRequestOrigin` plus the path. In block 2, `$link_id` expands inside the double-quoted `htu` argument, the same way it does in the curl URL. `ath` is base64url SHA-256 of the token's ASCII bytes, matching `AccessTokenHash`. `iat` comes from `date -u +%s`, and `jti` is 16 random bytes in hex.
  - Signature: `openssl asn1parse` prints each DER INTEGER. The helper strips leading zeros and left-pads each to 64 hex characters, which handles both the 33-byte (high bit set) and the short (<32-byte) cases. `test "${#rs}" -eq 128` aborts under `set -e` if the parse fails. Bash's `printf "\xHH…"` writes the raw 64-byte `r‖s`, NUL bytes included.
  - Both blocks include `{{Helpers}}` and run in the key directory, so `agent.pem` and `agent.spki` are there for `dpop_proof`.
  - Record: `## Results` (the gates for the round-4 fix pass) lists the prompt test at 1 of 1. It also records an out-of-band check: the extracted helper ran with 20 fresh keys, and every proof passed `DPoPProof.Validate` (20 of 20). The `### How to validate` smoke list includes the prompt test.

## Issues

None. No command was run beyond read-only inspection (`git show`, `rg`, `sed`).
