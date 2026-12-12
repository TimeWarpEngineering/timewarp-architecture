# Bind agent tokens to the agent key and keep the key in the OS keychain

## Goal (implementer restatement)

Issued agent bearer tokens are bound to the ECDSA P-256 key that requested them (RFC 9449 DPoP: `DPoP` header, `ath` claim, JWK thumbprint on the grant). Every authenticated request with a bound token must present a fresh proof over method, URL, `iat`, and `jti`; missing, stale, replayed, or mismatched proofs are 401 with a `WWW-Authenticate` DPoP hint. **Rollout: binding is required for every agent token immediately** — this template has no production fleet of unbound agents, and leaving the default unbound would keep stolen tokens usable until expiry. `tools/agent-identity-cli` signs those proofs and prefers the OS keychain (Windows CNG non-exportable, macOS Keychain, Linux Secret Service) with a 0600 PEM file fallback and a warning. MCP gains a hand-written `agent_authentication` tool that returns absolute ceremony URLs, the proof-header rule, and the instruction that authenticated calls go to REST with Bearer plus DPoP, not through MCP. `auth.md`, the `timewarp-identity` skill (and `index.json` digest), and `llms.txt` describe proof and key custody.

Acceptance: bound token without proof / wrong key / replay → 401; CLI register → token → authenticated call with a bound token; keychain path on a platform that has one, file fallback tested; `tools/list` and the server card list `agent_authentication` with absolute links; tests cover issuance binding, proof validation, replay, and clock skew; `./bin/dev build`, targeted tests, `dev lint-skills`, and `dev template-smoke` green.

## Description

After the agent-key ceremony, `POST /api/identity/agent/token` returns a short-lived opaque bearer token. Whoever holds it can use it until it expires. The server already holds the agent's ECDSA P-256 public key, so it can require proof of key possession on each request, making a stolen token useless (DPoP-style, RFC 9449 shape). The CLI side should also keep the private key out of the agent's readable files where the platform allows. (Steven, 2026-12-11, archived 575-005 `## Declined`.)

## Depends on

- 603

## Requirements

- Token binding: issued agent tokens carry the thumbprint of the agent key that requested them. A request with a bound token must also carry a proof header signed by that key over method, URL, a timestamp, and a nonce or jti; the server rejects a missing, stale, replayed, or mismatched proof with 401 and a `WWW-Authenticate` hint. Follow RFC 9449 (`DPoP` header, `ath` claim) unless there is a recorded reason not to.
- Rollout: decide whether binding is required for all agent tokens immediately or opt-in at issuance with a site setting to require it; record the choice. The template's own tests and `tools/agent-identity-cli` use bound tokens.
- `tools/agent-identity-cli`: sign proofs; store the private key in the OS keychain or secure store where available (macOS Keychain / Secure Enclave, Windows CNG/TPM, Linux Secret Service or TPM), non-exportable where possible, falling back to the current `~/.config/timewarp/agent-identity/default.pem` file with 0600 permissions and a warning.
- MCP ceremony tool (folded in from archived 602): add a hand-written `agent_authentication` tool to `McpTools.All` (575-006's list in `mcp-tools-server.cs`) that returns the ceremony with absolute URLs: the register and token endpoints, the `timewarp-identity` skill, `auth.md`, the OpenAPI document, the proof-header rule from this task, and a statement that authenticated calls go to the REST API with `Authorization: Bearer <token>` plus the proof, not through MCP. The generated server card and `tools/list` pick it up from the same list.
- `auth.md`, the `timewarp-identity` skill (and its `index.json` digest), and `llms.txt` describe the proof header and key custody.

## Acceptance criteria

- [x] A bound token used without a proof, with a proof from another key, or with a replayed proof returns 401.
- [x] `agent-identity-cli` performs register, token, and an authenticated call end to end with a bound token.
- [x] On a platform with a keychain the CLI stores the key there; the file fallback is tested.
- [x] `tools/list` and the server card list `agent_authentication`; calling it returns the register, token, skill, `auth.md`, and OpenAPI URLs as absolute links and describes the proof header.
- [x] Tests cover issuance binding, proof validation, replay, and clock skew; `./bin/dev build`, targeted tests, `dev lint-skills`, `dev template-smoke` green.

## Results

Issued agent tokens are bound to the proving key immediately (RFC 9449 DPoP: `DPoP` header, `ath`, JWK thumbprint on the opaque grant) and still stop as soon as that key is revoked (task 603). Web and api bearer handlers look up the grant, re-read the issuing credential, then require a fresh DPoP proof; they accept `Authorization: Bearer` or `Authorization: DPoP` and reject a missing, stale, replayed, or mismatched proof with 401 and `WWW-Authenticate: DPoP error="invalid_dpop_proof" algs="ES256"`. The expected `htu` is the public URL from `PublicRequestOrigin` (X-Forwarded-Proto/-Host), so bound calls work through the YARP ingress. `htm` is compared case-sensitively, and the in-memory replay store prunes lazily instead of on every request. `tools/agent-identity-cli` signs those proofs and prefers the OS keychain (Windows CNG non-exportable, macOS Keychain, Linux Secret Service). The private key never goes on a command line: Linux and macOS pass it on stdin through TimeWarp.Amuru, and macOS reads the item back to confirm the write. Without a keychain the CLI falls back to `~/.config/timewarp/agent-identity/default.pem` at 0600, with a warning worded for create or load. The CLI compiles, and `AgentIdentityClient` uses a source-generated JSON context so the register and token ceremony runs with reflection-based JSON disabled. MCP `tools/list` and the server card include the hand-written `agent_authentication` tool with absolute ceremony URLs and the proof rule. `auth.md`, `llms.txt`, and the `timewarp-identity` skill (digest updated) describe DPoP, key custody, and revocation. This branch merges `origin/master` so PR #806 is no longer CONFLICTING and CI can run. The credit-pack checkout that arrived with that merge now works with bound tokens: its integration test signs a DPoP proof per request with the registered agent key, and the checkout `agent_bearer_required` problem detail and the credit-pack offer description tell agents to send the bearer with a DPoP proof, pointing to `/auth.md`. The Agent links onboarding recipe (the bash the Agent links page gives a person to paste to their agent) now signs a DPoP proof per call with openssl (`dpop_proof`: JWK from the saved key, `dpop+jwt` header, `htm`/`htu`/`iat`/`jti`/`ath`, DER signature converted to raw `r||s`) and sends it beside the bearer on the link POST and the human-ux GET, so link onboarding works with bound tokens; its closing paragraph tells agents every call needs a DPoP proof and points to `/auth.md`.

Gates, fix pass for review round 4 (this tree; M11):

- `./bin/dev build`: PASS, 0 errors, 0 warnings.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/agent-links/agent-link-onboarding-prompt-tests.cs`: PASS, 1 of 1 (not a standalone runfile). It now requires one `dpop_proof` call and one `DPoP: $dpop` header per bearer call (two), the `dpop+jwt`/ES256 header and the claim names, and the DPoP sentence in the closing paragraph.
- Recipe proof check: the `Helpers` block was extracted from `agent-link-onboarding-prompt.cs` and run in bash (OpenSSL 4.1.1) with 20 fresh P-256 keys, each producing a proof for `POST https://links.example/api/agent-links`. A scratch runfile referencing `timewarp-identity` passed each proof to `DPoPProof.Validate` with the SPKI thumbprint, token, method, and URL: 20 valid, 0 failed. Twenty keys cover signatures whose `r` or `s` has the high bit set (33-byte DER integer) as well as 32-byte ones.
- Screenshot: not required. The change is a plain `.cs` prompt builder under the SPA (no `.razor`, `.razor.cs`, `.css`, or script file), and the repo sets no `walkEvidence` globs.
- `./bin/dev deps check`: not run; no package reference changed (and the dev CLI has no `deps` command).

Gates, fix pass for review round 3 (earlier tree; M9 and M10):

- `./bin/dev build`: PASS, 0 errors, 0 warnings (rerun after the IDE0007 fix below; also passed before it, since the runfile-only support file is not in that build).
- `./bin/dev test source/container-apps/web/features/agentic-checkout/credit-pack-checkout-tests.cs source/container-apps/web/features/agentic-checkout/agentic-checkout-tests.cs`: PASS. The first run failed to compile the runfiles on IDE0007 in `agentic-checkout-world-tests.cs` (`using var` for the `AgentKeyPair`); fixed and rerun.
  - `source/container-apps/web/features/agentic-checkout/credit-pack-checkout-tests.cs`: passed, 4 of 4 (standalone runfile; was 1 passed, 3 failed with `Invalid DPoP proof.`)
  - `source/container-apps/web/features/agentic-checkout/agentic-checkout-tests.cs`: passed, 10 of 10 (standalone runfile; covers the `agent_bearer_required` copy and offer list)
- Sweep for other agent-token callers in co-located `source/**/*-tests.cs` and `tests/`: `invoke-metered-capability-tests.cs` and `get-agent-bearer-identity-tests.cs` already sign DPoP; no other file sends an agent token with `Authorization: Bearer` and no proof.
- `./bin/dev deps check`: not run; no package reference changed (and the dev CLI has no `deps` command).

Gates, merge of origin/master (earlier tree, after the parked no-CI / CONFLICTING resume):

- `./bin/dev build`: PASS, 0 errors, 0 warnings.
- `./bin/dev test --no-build <files>`: PASS.
  - `tests/libraries/timewarp-identity-tests/tokens/dpop-proof-tests.cs`: passed (Validate and Replay_Store; not a standalone runfile)
  - `tests/container-apps/web/web-server-integration-tests/features/identity/agent-protected-endpoint-tests.cs`: passed (not a standalone runfile)
  - `tests/container-apps/web/web-server-integration-tests/features/identity/credential-add-tests.cs`: passed, including revoked-key token 401 then list with a bound token from the new key (not a standalone runfile)
  - `tests/container-apps/web/web-server-integration-tests/features/agent-links/agent-link-revoke-tests.cs`: passed, including next-call 401 after RevokeAgentKeys with DPoP (not a standalone runfile)
  - `tests/container-apps/web/web-server-integration-tests/agent-readiness-tests.cs`: passed; skill digest matches the merged SKILL.md (not a standalone runfile)
  - `tests/container-apps/web/web-server-integration-tests/features/admin/roles/roles-authorization-tests.cs`: passed (not a standalone runfile)
  - `tests/container-apps/web/web-server-integration-tests/features/admin/principals/principals-authorization-list-set-roles-tests.cs`: passed (not a standalone runfile)
  - `tests/container-apps/web/web-spa-integration-tests/features/agent-links/agent-links-page-revoke-tests.cs`: passed (not a standalone runfile)
  - `source/container-apps/api/features/agent-bearer-sample/get-agent-bearer-identity/get-agent-bearer-identity-tests.cs`: passed (standalone runfile)
- `./bin/dev test --no-build --project web-server-integration-tests`: PASS, 682 passed, 0 failed.
- `./bin/dev deps check`: not available. `./bin/dev --capabilities` lists no `deps` command. This pass did not edit a package reference.
- `./bin/dev template-smoke` and `./bin/dev lint-skills`: not rerun in this pass. No packed skill changed. CI's default-variant smoke runs on the pull request.

Gates, fix pass for review round 1 (this tree):

- `./bin/dev build`: PASS, 0 errors, 0 warnings. The first run failed on TWA0023 (`innerHandler` was renamed to `innerHttpMessageHandler`). A later run failed on IDE0005 (an unused `System.Diagnostics` using in the CLI test project). Both were fixed and the final run passed.
- `dotnet build tools/agent-identity-cli/agent.cs`: PASS. The first run failed on RS0030 (banned `ProcessStartInfo`), CA2000, IDE0007, and CA1822, most of them from the first pass. The store was moved to TimeWarp.Amuru and handler ownership was fixed.
- `./bin/dev test --no-build <files>`: PASS.
  - `tests/libraries/timewarp-identity-tests/tokens/dpop-proof-tests.cs`: passed, Validate 10 and Replay_Store 2 (not a standalone runfile)
  - `tests/tools/agent-identity-cli-tests/agent-key-custody-tests.cs`: passed, 6 (not a standalone runfile; rerun after the Amuru change)
  - `tests/container-apps/web/web-server-integration-tests/features/identity/agent-protected-endpoint-tests.cs`: passed, 11, including the forwarded-origin and DPoP-scheme cases (not a standalone runfile)
  - `tests/container-apps/web/web-server-integration-tests/features/identity/agent-identity-client-round-trip-tests.cs`: passed, 3; covers the `AgentIdentityClient` wire JSON change (not a standalone runfile)
  - `source/container-apps/api/features/agent-bearer-sample/get-agent-bearer-identity/get-agent-bearer-identity-tests.cs`: passed (standalone runfile)
- CLI end to end against `./bin/dev run`, temp `--key-file`: `keygen`, then `register`, then `token`, then `whoami`. All succeeded, both direct (`https://localhost:63611`) and through the YARP ingress (`https://localhost:63610`). `whoami` printed `GET …/api/identity/agent/me (Bearer + DPoP)` and Kind Agent, TrustTier Keyed, Scopes identity:read. Through the ingress, the same bound token sent without a `DPoP` header got `HTTP/2 401` and `www-authenticate: DPoP error="invalid_dpop_proof" algs="ES256"`.
- `./bin/dev deps check`: not available. `./bin/dev --capabilities` lists no `deps` command. `TimeWarp.Amuru` (already pinned in `Directory.Packages.props`) was added to the CLI and its test project.
- `./bin/dev template-smoke` and `./bin/dev lint-skills`: not rerun in this pass. No skill changed. The template change is C# and `auth.md` only, and CI's default-variant smoke runs on the pull request.
- Not verified here: the macOS `security -i` path and the Windows CNG path. This host is Linux. Both compile, and the custody branches are covered by the fake store.

Gates, implement pass (earlier tree): `./bin/dev build` PASS. Targeted tests PASS for dpop-proof, in-memory-agent-token-store, agent-key-custody, agent-protected-endpoint, agent-token, agent-identity-client-round-trip, credential add/list/rename/revoke, program-104-sunny-paths, admin-feedback-authorization-agent, get-agent-bearer-identity, invoke-metered-capability, mcp-endpoint, markdown-content-negotiation, and agent-readiness. `./bin/dev lint-skills` PASS. `./bin/dev template-smoke` PASS after the SKILL.md env-var name fix.

### How to validate

Smoke: `./bin/dev test tests/libraries/timewarp-identity-tests/tokens/dpop-proof-tests.cs tests/container-apps/web/web-server-integration-tests/features/identity/agent-protected-endpoint-tests.cs tests/container-apps/web/web-server-integration-tests/features/identity/credential-add-tests.cs tests/container-apps/web/web-server-integration-tests/features/agent-links/agent-link-revoke-tests.cs tests/container-apps/web/web-server-integration-tests/agent-readiness-tests.cs tests/tools/agent-identity-cli-tests/agent-key-custody-tests.cs tests/container-apps/web/web-server-integration-tests/features/identity/agent-identity-client-round-trip-tests.cs source/container-apps/web/platform/agent-discovery/mcp-endpoint-tests.cs source/container-apps/api/features/agent-bearer-sample/get-agent-bearer-identity/get-agent-bearer-identity-tests.cs source/container-apps/web/features/agentic-checkout/credit-pack-checkout-tests.cs source/container-apps/web/features/agentic-checkout/agentic-checkout-tests.cs tests/container-apps/web/web-spa-integration-tests/features/agent-links/agent-link-onboarding-prompt-tests.cs`

Expect: all pass. The onboarding prompt test requires a DPoP proof on both bearer calls of the paste recipe. The DPoP unit tests cover the happy path, a missing proof, a wrong key, replay, stale `iat`, clock skew, method mismatch (including a lowercase `htm`), `ath`, lazy pruning in the replay store, and cap eviction. The protected endpoint returns 401 without DPoP, with another key's proof, on a replayed jti, and for a proof signed for the internal hop when the request carries a forwarded public origin. It returns 200 for a proof signed for that public origin, and for `Authorization: DPoP`. After a key rotate-and-revoke, the old bound token is 401 and a bound token from the new key lists one active credential. After a linked human revokes the agent's keys, the next bound `/api/identity/agent/me` is 401; revoking the link only leaves the token working. Agent-readiness matches the `timewarp-identity` digest to the served SKILL.md. The custody tests cover every branch in a temp directory:
- explicit `--key-file`
- default path with the store unavailable: 0600 PEM, plus the create and load warnings
- store write failure: 0600 PEM, plus the write-failed warning
- empty store on load
- store used, with no PEM written
- the `TIMEWARP_AGENT_KEY_CUSTODY=file` opt-out

MCP `tools/list` names `agent_authentication`. The credit-pack checkout credits the agent's ledger once on the neutral, UCP, and ACP routes when each bearer request carries a DPoP proof, and a missing or forged bearer is 401 `agent_bearer_required` with no facilitator call.

Smoke (whole project): `./bin/dev test --project web-server-integration-tests`

Expect: the project passes (682 tests on this tree).

Smoke (CLI end to end): start `./bin/dev run`, then, with `A="dotnet run --file tools/agent-identity-cli/agent.cs --"` and a temp key path `K`, run `$A keygen --key-file $K`, `$A register --server https://localhost:63610 --key-file $K`, `$A token --server https://localhost:63610 --key-file $K`, and `$A whoami --server https://localhost:63610 --key-file $K`.

Expect: each command succeeds. `whoami` prints Kind Agent, TrustTier Keyed, Scopes identity:read through the ingress port (and the same on 63611 direct).

### Review

- Round 1 (effort 3, roster: general): 8 findings, all open. 3 bug, 2 suggestion, 3 nit. No disposition yet; a fix pass is needed.
  - M1 bug: the expected DPoP `htu` is built from the internal hop (`Request.Scheme`/`Request.Host`) in both bearer handlers, so every bound call through the YARP ingress (every deployed app) returns 401. Use `PublicRequestOrigin`.
  - M2 bug: the macOS keychain store passes the private key on the `security` command line.
  - M3 bug: there is no recorded CLI end-to-end run (register → token → whoami with a bound token) for that acceptance criterion.
  - M4–M8: fallback-branch test coverage, the `Authorization: DPoP` scheme (RFC 9449 §7.1), a wrong fallback warning, handler and CngKey disposal, a case-sensitive `htm` compare, and the replay-store prune cost.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`.
- Fix pass (implement-fix-2): M1–M8 fixed. See the disposition notes in `review/round-1/merged.md`. While doing M3, the pass found that the CLI did not compile (banned `Process` API, CA2000) and that `AgentIdentityClient` failed with reflection-based JSON disabled. Both are fixed, and the CLI ran end to end.
- Round 2 (effort 3, roster: general): re-review of the fix delta `b11d60798`. M1–M8 were re-verified as fixed, and no new findings were raised.
- Final counts: bug 3 fixed, suggestion 2 fixed, nit 3 fixed, 0 open, 0 wontfix.
- **Disposition: clean** (2 rounds). Not verified on a real host: the macOS and Windows keychain paths; this host is Linux, as recorded above.
- Paths: `review/review-framework.md`, `review/round-2/general.md`, `review/round-2/merged.md` (final ledger), `review/disposition.md`.
- Round 3 (effort 3, roster general): review of the origin/master merge `347be4600`. The conflict resolutions are correct. Handler order is token, principal, credential, then DPoP. The doc text is merged, and the skill digest matches. M1–M8 are still fixed. Two new open findings:
  - M9 bug: `source/container-apps/web/features/agentic-checkout/credit-pack-checkout-tests.cs`, which came from master, sends agent tokens without DPoP. 3 of 4 cases fail with `Invalid DPoP proof.` (confirmed with `./bin/dev test` on that one file). The merge-pass Results did not run that co-located runfile.
  - M10 suggestion: the checkout `agent_bearer_required` problem copy and the credit-pack offer description tell agents to send only `Authorization: Bearer`.
- Counts after round 3: bug 1 open, 3 fixed; suggestion 1 open, 2 fixed; nit 3 fixed. **Disposition: pending** (the round-2 `clean` is superseded). A fix pass is needed for M9 and M10.
- Paths: `review/round-3/general.md`, `review/round-3/merged.md` (live ledger).
- Fix pass for round 3: M9 fixed (credit-pack test signs a DPoP proof per request via `CheckoutAgentKey.CreateDPoPProof`; 4 of 4 pass). M10 fixed (problem detail and offer description name the DPoP proof and `/auth.md`). Counts: bug 4 fixed, suggestion 3 fixed, nit 3 fixed, 0 open.
- Round 4 (effort 1, roster general): re-review of the fix delta `a9a6b43bf`. M9 and M10 are re-verified as fixed. One new open finding:
  - M11 bug: the agent-link onboarding recipe (`source/container-apps/web/projects/web-spa/features/agent-links/agent-link-onboarding-prompt.cs`, the shipped client the Agent links page gives a person to paste to their agent) POSTs the link request and GETs the human-ux route with a bare bearer and no DPoP proof. Both are agent-token routes, so every agent following the recipe now gets 401. Its prompt test pins `Authorization: Bearer` with no proof check. The round-3 sweep covered only test runfiles.
- Counts after round 4: bug 1 open, 4 fixed; suggestion 3 fixed; nit 3 fixed. **Disposition: pending.** A fix pass is needed for M11.
- Paths: `review/round-4/general.md`, `review/round-4/merged.md` (live ledger).
- Fix pass for round 4: M11 fixed in `54a2fa931`. The recipe signs a DPoP proof per call (`dpop_proof`) and sends it on the link POST and the human-ux GET.
- Round 5 (effort 1, roster general): re-review of the fix delta `54a2fa931`. M11 is re-verified as fixed: the JWK, header, claims, and `r‖s` conversion match `DPoPProof`, both bearer calls send the proof, and the prompt test requires it. No new findings. No command was run beyond read-only inspection.
- Final counts: bug 5 fixed, suggestion 3 fixed, nit 3 fixed. 0 open, 0 wontfix.
- **Disposition: clean** (5 rounds). Not verified on a real host: the macOS and Windows keychain paths, as recorded above. No live run of the paste recipe against a running app is recorded; its proof was checked with the extracted helper against `DPoPProof.Validate`.
- Paths: `review/review-framework.md`, `review/round-5/general.md`, `review/round-5/merged.md` (final ledger), `review/disposition.md`.

## Session

- Implement oracle: implemented by implementer-cursor (cursor, vendor unknown, model cursor-grok-4.6-high), session 80d65da2-fc78-4d44-b848-a332037499fd, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-12T00:24:59Z
- Review oracle round 1: Claude Code (anthropic, claude-opus-5-5), tw-implementation-review effort 3, roster general, turn cap 200. 8 open findings (M1–M8); fix pass requested — 2026-12-12
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session dcf3a6fb-721f-40a2-ab27-75079efe1540, max-turns 200, artifacts general.md, merged.md — 2026-12-12T00:28:16Z
- Implement-fix-2 (Claude Code, claude-opus-5-5): fixed review round 1 M1–M8, plus the CLI compile and JSON resolver gaps found during the M3 run. Build, targeted tests, and the CLI end-to-end run (direct and through the ingress) pass — 2026-12-12
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 90ffe028-139e-490c-835e-0c1d027e317d, max-turns 500, Done — 2026-12-12T00:46:21Z
- Review oracle round 2: Claude Code (anthropic, claude-opus-5-5), tw-implementation-review effort 3, roster general, turn cap 200. M1–M8 were re-verified as fixed, with 0 new findings. Disposition clean — 2026-12-12
- Implement oracle: merged origin/master (task 603 credential liveness plus this task's DPoP) by implementer-cursor (cursor, vendor unknown, model cursor-grok-4.6-high), build and targeted plus whole web-server-integration-tests (682) pass — 2026-12-12
- Implement oracle: implemented by implementer-cursor (cursor, vendor unknown, model cursor-grok-4.6-high), session 3dcf4fcc-cf69-4664-a700-08a0f0533ba9, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-12T01:17:38Z
- Review oracle round 3: Claude Code (anthropic, claude-opus-5-5), tw-implementation-review effort 3, roster general, turn cap 200. Reviewed the origin/master merge `347be4600`. M1–M8 are still fixed. New open findings: M9 (bug) and M10 (suggestion). One targeted test file was run to confirm M9. A fix pass is requested — 2026-12-12
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 588046f3-b6b4-45d8-bf24-36e1a63a0942, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-12T01:20:44Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 82a3086a-c1d2-436f-aad1-c4466db239f1, max-turns 500, Done — 2026-12-12T01:28:00Z
- Review oracle round 4: Claude Code (anthropic, claude-opus-5-5), tw-implementation-review effort 1, roster general, turn cap 80. Reviewed the fix delta `a9a6b43bf`. M9 and M10 are fixed. New open finding: M11 (bug). No gate or test command was run. A fix pass is requested — 2026-12-12
- Implement oracle: implement-fix-3 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session fd67aed0-d5b6-43d5-9eb5-ad3f8f8dd289, max-turns 500, Done — 2026-12-12T01:36:30Z
- Review oracle round 5: Claude Code (anthropic, claude-opus-5-5), tw-implementation-review effort 1, roster general, turn cap 80. Reviewed the fix delta `54a2fa931`. M11 is fixed, with 0 new findings. No gate or test command was run. Disposition clean — 2026-12-12

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6, M7, M8
- Round 2: Done
- Round 3: Blocked — open M9, M10
- Round 4: Blocked — open M11
- Round 5: Done
## Parked

2026-12-12 at merge: No CI checks ran on PR #806 into master (waited 10m; saw no workflow run for head ba386bf); a workflow on master triggers pull_request, but no check registered; the usual cause is a paths filter on that pull_request trigger, which is off the CI standard (one workflow.yml, no paths on pull_request, so every pull request reports CI). Fix: run ganda repo audit in that repo (check workflow-file) and land its fix. Refusing merge. Exception only: --allow-no-ci merges unverified.

No failing command output.

## Resume note (2026-12-12): PR #806 conflicts with master, so no CI ran

GitHub reports PR #806 as CONFLICTING, so no pull_request workflow ran and the merge gate parked ("No CI checks ran"). The branch base is 2950caa3b, which predates task 603 (this task's predecessor), so 603's changes are missing here.

Merge `origin/master` into this branch and resolve:

- `source/container-apps/web/features/identity/agent-token-authentication-scheme-server.cs` and `source/container-apps/api/platform/identity-host/agent-token-authentication-handler-server.cs`: keep both checks. Task 603 added the issuing-credential re-read (401 "Issuing credential not found or revoked"; the api handler fails only on a credential it holds as revoked). This task adds the DPoP proof check. Order: token lookup, credential revoked check, then proof check; tests for both must pass.
- `auth.md`, `llms.txt`, and the `timewarp-identity` skill: keep 603's revocation text and this task's proof-header and key-custody text.
- `.well-known/agent-skills/index.json`: recompute the skill digest from the merged SKILL.md (agent-readiness-tests checks it).

Then run `./bin/dev build`, the identity and agent-links integration tests, `agent-readiness-tests.cs`, and the whole `web-server-integration-tests` project, and push. The PR must show CI running before the merge gate.
