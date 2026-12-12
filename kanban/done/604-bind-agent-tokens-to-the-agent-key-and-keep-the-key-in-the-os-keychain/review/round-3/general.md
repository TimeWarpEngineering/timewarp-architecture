# Round 3 — general
**Date:** 2026-12-12
**Scope reviewed:** merge commit `347be4600` (origin/master `7e9277254` into the task branch) and the kanban commit `536d49ed5`. I read the conflict resolutions (`git show --remerge-diff 347be4600`) and every agent-token caller that master added after the branch base `2950caa3b`. Prior IDs M1–M8 were re-checked against the merged handlers.

## Summary

The merge brings in task 603 (credential liveness). The conflict resolutions follow the resume note. Both bearer handlers now run token lookup, then the principal check, then the credential check, then DPoP. The Design regions describe that order, and a revoked key does not use up a DPoP jti. The `auth.md`, `llms.txt`, and SKILL.md text keeps both tasks' wording. The `index.json` digest (`57b17b14…`) matches `sha256sum` of the merged SKILL.md. The 603 tests that call agent endpoints (agent-link-revoke, credential-add, roles and principals authorization) were moved to `BoundAgentHttp`.

The merge missed one master-side caller. `credit-pack-checkout-tests.cs` came in from master (commit `2f92b1a18` is not an ancestor of the branch base). It still sends a bare `Authorization: Bearer` with no DPoP proof, so 3 of its 4 cases now fail. The checkout problem copy also still tells agents to send only the bearer.

## Issues

### Issue 1 — Severity: bug
- File: source/container-apps/web/features/agentic-checkout/credit-pack-checkout-tests.cs:323 (`SendAsync`), 272 (`RegisterAgentAsync`)
- Description: This test arrived with the origin/master merge. It registers an agent and issues a token, then calls the checkout routes with only `Authorization: Bearer <token>`. `CheckoutBuyerContext` authenticates with `AgentTokenDefaults.Scheme`, and that handler now requires DPoP on every token. The buyer is therefore null, and the credit-pack complete returns 401 `agent_bearer_required` where the test expects 402 or 201. Targeted check, one command, run to confirm this suspected bug: `./bin/dev test source/container-apps/web/features/agentic-checkout/credit-pack-checkout-tests.cs`. Result: FAILED, 1 passed and 3 failed (Neutral, Ucp, and Acp `..._With_Agent_Bearer_Should_Credit_The_Ledger_Once`). The handler log says `agent-token was not authenticated. Failure message: Invalid DPoP proof.` The `## Results` record for the merge pass ran the whole `web-server-integration-tests` project and a list of files. It did not run this co-located runfile, even though the merge added it and it carries agent tokens. So the record says green while this file is red.
- Suggestion: Keep the `IntegrationSoftwareAgentKey` / `CheckoutAgentKey` from `RegisterAgentAsync` and sign a DPoP proof per request, as `invoke-metered-capability-tests.cs` `GetMeteredWithBearer` does: `DPoPProof.Create(agentKeyPair, method, DPoPProof.Htu(requestUri), accessToken)`. The forged-bearer case can stay without a proof. Update the Design region. Rerun this file and `agentic-checkout-tests.cs`. Then search every co-located `*-tests.cs` under `source/` for agent-token callers that the project run does not reach, and record each run in `## Results`.
- Status: open

### Issue 2 — Severity: suggestion
- File: source/container-apps/web/features/agentic-checkout/checkout-service-application.cs:161; source/container-apps/web/features/agentic-checkout/digital-offer-catalog-application.cs:40
- Description: The agent-facing 401 `agent_bearer_required` problem detail says "Send the agent's bearer token (Authorization: Bearer) so the credit has an owner." The offer description says "needs the agent's bearer token." An agent that follows that copy sends no DPoP proof and gets the same 401 again. Under this task, every agent token is bound. The checkout copy predates this branch, but this task's rollout made it wrong. Rounds 1 and 2 did not catch it.
- Suggestion: Name both headers in the problem detail, for example "Send the agent's token as Authorization: Bearer plus a DPoP proof signed by the agent key (see /auth.md)." Make the same change in the offer description.
- Status: open

## Prior IDs (M1–M8)

They were re-checked on the merged handlers. M1 (`PublicRequestOrigin` htu), M5 (DPoP scheme), and M8 (ordinal `htm`) are still in both handlers after the reorder. M2, M3, M4, M6, and M7 are in files the merge did not touch. All remain fixed.
