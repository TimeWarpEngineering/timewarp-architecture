# Require explicit endpoint and model alongside host AI API key

## Goal (implementer restatement)

The host chat target is an atomic triplet: `AI:Endpoint`, `AI:Model`, and `AI:ApiKey`. Setting only the key must no longer pair that key with the xAI defaults. When the key is present, endpoint and model must be explicitly set and valid (operator-trusted `http`/`https` URL without userinfo/query/fragment; model passing `ChatTargetFields.IsAcceptableModel`). Startup options validation and `dev run` preflight name the missing keys. Setup hints and host-managed notices on Admin → AI, Profile, and Ask show the active host endpoint and model, never the key, and explain that the deployment target overrides site and personal targets.

Acceptance: `HostChatTarget.From` has no silent xAI fallback; incomplete host config fails closed at validation/preflight; hints and UI cover all three keys; tests cover complete host targets, partial/missing endpoint or model, non-xAI host endpoints (including local `http`), and host-managed UI.

Audit fix: `GetAgentChatConfiguration.Response.Endpoint` stays a string with no CA1056 suppression (the name is not URI-like). Host-target unit tests live in the web-server integration suite so they do not add a co-located runfile NoWarn preamble above the baseline.

Fix pass (review round 1): close M1–M8. Shipped docs (readme, tw-blazor, tw-deploy, the `dev run` Design) describe the three-key setup with no defaults; the Ask host line is inset, muted, and outside the live region; `dev run` says web-server will not start when the key is set without endpoint or model; Profile says "Your key is saved" only when a readable key is stored; the configuration response returns `Endpoint` only for the host target; the dev-cli drift test checks the example endpoint and model; one user-facing term, "deployment chat target", is in glossary.md; the unused `ResolvedChatTargetOrigin` is gone.

## Description

`HostChatTarget.From(AiChatOptions)` (`source/container-apps/web/features/agent-chat/chat-target-resolver-application.cs`) currently activates the host chat target whenever `AI:ApiKey` is non-whitespace and silently falls back to `AiChatDefaults.DefaultEndpoint` (`https://api.x.ai/v1`) and `AiChatDefaults.DefaultModel` (`grok-4.7`) when `AI:Endpoint` or `AI:Model` is blank.

An API key is always tied to a specific provider and endpoint. Silently pairing a host `AI:ApiKey` with xAI defaults fails when the operator supplies an OpenAI, OpenRouter, Anthropic, Gemini, or self-hosted key, and hides the fact that the host target is an atomic `(Endpoint, Model, ApiKey)` triplet. Likewise, `AiChatDefaults.SetupCommand`, `AiChatDefaults.DeployedSetupHint`, `tools/dev-cli/services/ai-preflight.cs`, and the host-managed UI notices in `AiPage.razor`, `ProfilePage.razor`, and `AgentAsk.razor` currently reference only `AI:ApiKey`.

## Propagation

likely

## Requirements

- **Atomic host chat target (`AI:Endpoint`, `AI:Model`, `AI:ApiKey`):**
  - Update `HostChatTarget.From(AiChatOptions)` so setting `AI:ApiKey` no longer silently falls back to `AiChatDefaults.DefaultEndpoint` or `AiChatDefaults.DefaultModel`.
  - When `AI:ApiKey` is set (non-whitespace), `AI:Endpoint` and `AI:Model` must also be explicitly set and valid (`AI:Endpoint` as an absolute `http`/`https` URL without userinfo/query/fragment—operator-trusted so local dev endpoints like Ollama still work; `AI:Model` passing `ChatTargetFields.IsAcceptableModel`).
  - Never mix a host `AI:ApiKey` with a site or user endpoint/model.
  - Surface a clear, actionable configuration error when `AI:ApiKey` is set without `AI:Endpoint` or `AI:Model` (validate on startup / options validation and in `AiPreflight`), naming the missing keys rather than failing obscurely at chat time with a 401/404 against xAI.
- **Operator setup hints and dev-cli preflight:**
  - Update `AiChatDefaults.SetupCommand` and `AiChatDefaults.DeployedSetupHint` (`source/container-apps/web/features/agent-chat/ai-chat-contracts.cs`) so they instruct setting `AI:Endpoint`, `AI:Model`, and `AI:ApiKey` (or `AI__Endpoint`, `AI__Model`, `AI__ApiKey` in deployed environments).
  - Update `tools/dev-cli/services/ai-preflight.cs` to check and report all three host keys consistently.
- **Admin → AI and Profile host-managed UI notices:**
  - When the host target is active (`ManagedByHost` / `SupersededByHost`), show the active host `Endpoint` and `Model` (never the API key) on `Admin → AI` (`AiPage.razor`) and `Profile` (`ProfilePage.razor`), and clearly explain that the deployment chat target overrides site and personal targets.

## Checklist

- [x] Remove silent xAI endpoint/model fallback from `HostChatTarget.From(AiChatOptions)` and enforce complete host triplet validation
- [x] Add clear startup / options validation when `AI:ApiKey` is configured without `AI:Endpoint` or `AI:Model`
- [x] Update `AiChatDefaults` setup hints and `tools/dev-cli/services/ai-preflight.cs` to cover `AI:Endpoint`, `AI:Model`, and `AI:ApiKey`
- [x] Update host-managed notices in `AiPage.razor`, `ProfilePage.razor`, and `AgentAsk.razor` to reflect the full host chat target (displaying host endpoint and model, never the key)
- [x] Update existing tests and add coverage for complete host targets, partial/missing `AI:Endpoint` or `AI:Model`, non-xAI host endpoints, and host-managed UI state
- [x] Verify build, tests, and `ganda repo audit`

## Results

The host chat target is now an atomic `(AI:Endpoint, AI:Model, AI:ApiKey)` triplet. Setting only the key no longer pairs it with the xAI defaults; incomplete host config fails at startup validation and `dev run` preflight with the missing key names (with the key set, `dev run` says web-server will not start). Admin → AI, Profile, and Ask show the active deployment chat target's endpoint and model (never the key) and say it overrides site and personal targets. The Ask configuration response returns `Endpoint` only when the deployment chat target won, so a site or personal endpoint is not sent to every Ask user. The readme, tw-blazor, and tw-deploy describe the three-key setup with no defaults, and glossary.md defines "deployment chat target". Host-target unit tests sit in the web-server integration suite (no co-located runfile NoWarn), and `GetAgentChatConfiguration.Response.Endpoint` is a string without a CA1056 suppression.

### How to validate

Smoke: `./bin/dev build`; `./bin/dev test` of the files listed below; open Admin → AI, Profile, and Ask with a complete host triplet and with no host key.

Expect: a host key without endpoint or model fails boot/preflight naming `AI:Endpoint` / `AI:Model`; a complete non-xAI host (including `http://localhost:11434/v1`) is the Ask target; host-managed notices show endpoint and model only; speech-to-text still uses `AiChatDefaults.SpeechEndpoint`.

Fix pass (review round 1, M1–M8), on the committed tree:

- `./bin/dev build` — PASS 0 Error(s), 0 Warning(s)
- `./bin/dev test source/container-apps/web/features/agent-chat/get-agent-chat-configuration/get-agent-chat-configuration-tests.cs` — PASS (adds site-target-hides-endpoint and host-target-reports-endpoint cases)
- `./bin/dev test tests/tools/dev-cli-tests/ai-preflight-tests.cs` — PASS (key-without-endpoint/model and missing-key leads; DefaultEndpoint/DefaultModel drift)
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/agent-ask-readiness-tests.cs` — PASS (host line has its class and sits outside the status live region)
- `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/clear-chat-target-playwright-tests.cs` — PASS (memory store; Profile shows "No key stored." and no "Your key is saved")
- `./bin/dev lint-skills` — PASS 17 skills (tw-blazor and tw-deploy edited; includes check-client-names)
- `./bin/dev deps check` — skipped (no package reference change)

Implement pass:

- `./bin/dev build` — PASS 0 Error(s), 0 Warning(s)
- `./bin/dev test source/container-apps/web/features/agent-chat/host-chat-target-tests.cs` — PASS
- `./bin/dev test source/container-apps/web/features/agent-chat/chat-target-status-tests.cs` — PASS
- `./bin/dev test source/container-apps/web/features/agent-chat/get-agent-chat-configuration/get-agent-chat-configuration-tests.cs` — PASS
- `./bin/dev test source/container-apps/web/features/agent-chat/site-chat-target-tests.cs` — PASS
- `./bin/dev test source/container-apps/web/features/agent-chat/user-chat-target-tests.cs` — PASS (includes `user-chat-target-harness-tests.cs`)
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/agent-chat/ai-chat-telemetry-tests.cs` — PASS
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/agent-chat/chat-target-admin-tests.cs` — PASS
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/agent-ask-readiness-tests.cs` — PASS
- `./bin/dev test tests/tools/dev-cli-tests/ai-preflight-tests.cs` — PASS
- `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/clear-chat-target-playwright-tests.cs` — PASS
- Other edited Playwright files (`ask-*-playwright-tests.cs`, `dark-theme-playwright-tests.cs`, `screenshot-playwright-tests.cs`, `page-context-redaction-playwright-tests.cs`) are not standalone runfiles (no `#if !JARIBU_MULTI`); CI runs the Playwright suite nightly
- `./bin/dev deps check` — skipped (no package reference change)
- `ganda repo audit` — host audit step after push

Audit fix (`analyzer-suppressions`): dropped the extra CA1056 on `GetAgentChatConfiguration.Response.Endpoint`; moved host-target unit tests to the web-server integration suite so they do not add a co-located runfile NoWarn preamble.

- `./bin/dev build` — PASS 0 Error(s), 0 Warning(s)
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/agent-chat/host-chat-target-tests.cs` — PASS (not a standalone runfile; no `#if !JARIBU_MULTI`; CI runs the project)
- `./bin/dev test source/container-apps/web/features/agent-chat/get-agent-chat-configuration/get-agent-chat-configuration-tests.cs` — PASS (covers `Response.Endpoint`)
- `./bin/dev deps check` — skipped (no package reference change)

Evidence recaptured in the fix pass by the Playwright host-key test (Chromium, in-process web-server and WASM SPA), host triplet `https://llm.example.test/v1` / `example-host-model`, never the key:

- [evidence/ai-page.png](evidence/ai-page.png) route /Admin/AI principal first passkey Administrator look at Managed by the host with Endpoint and Model
- [evidence/profile-page.png](evidence/profile-page.png) route /Profile principal first passkey Administrator look at "No key stored." then the deployment chat target notice, with no "Your key is saved"
- [evidence/agent-ask.png](evidence/agent-ask.png) route /Admin/AI principal first passkey Administrator look at the inset, muted deployment chat target line under the Ask header

See [evidence/readme.md](evidence/readme.md).

### Review

- Round 1 ran at effort 3 with the general roster (by-diff budget, 1078 lines). It raised 8 findings: 3 bugs (M1–M3), 4 suggestions (M4–M7), and 1 nit (M8).
- The fix pass on this task id fixed M1–M8.
- Round 2 ran at effort 2 with the general roster (by-diff budget, 503 lines). It checked M1–M8 against the fix delta, the Results record, and the three recaptured screenshots, and raised no new findings.
- Final counts (open/fixed/wontfix): bug 0/3/0, suggestion 0/4/0, nit 0/1/0.
- Disposition: **clean**. Nothing was marked wontfix, and there were no escalations.
- Files: [review/review-framework.md](review/review-framework.md), [review/round-1/merged.md](review/round-1/merged.md), [review/round-2/general.md](review/round-2/general.md), [review/round-2/merged.md](review/round-2/merged.md), [review/disposition.md](review/disposition.md).

## Session

- Created: 13345 (2026-12-11)
- Implement oracle: implemented by implementer-cursor (cursor, vendor unknown, model cursor-grok-4.6-high), session ac7d3f35-04cf-4f51-8ec9-5d5c64b7bc8f, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-12T01:27:08Z
- Evidence recapture: live `dev run` + playwright-cli (`ai-page.png`, `profile-page.png`, `agent-ask.png`) — 2026-12-12
- Implement oracle: implemented by implementer-cursor (cursor, vendor unknown, model cursor-grok-4.6-high, response model Grok 4.6 High), session c8d0b27c-9d05-460d-a8d3-1fd4ba426a9f, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-12T01:37:29Z
- Review oracle round 1: general reviewer (Claude Code, model claude-opus-5-5), effort 3, turn cap 200. 8 open findings (3 bug, 4 suggestion, 1 nit). Fix pass requested — 2026-12-12
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session f90a04c3-4c38-4024-9045-96ec0c769400, max-turns 200, artifacts general.md, merged.md — 2026-12-12T01:40:49Z
- Implement-fix oracle (round 1 findings M1–M8): Claude Code, model claude-opus-5-5 — 2026-12-12
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session b642b00c-e527-4a05-afbf-2026e0e999e1, max-turns 500, Done — 2026-12-12T01:54:39Z
- Review oracle round 2: general reviewer (Claude Code, model claude-opus-5-5), effort 2, turn cap 120. 0 open findings. Disposition clean — 2026-12-12

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6, M7, M8
- Fix pass for round 1: M1–M8 fixed (see review/round-1/merged.md disposition notes)
- Round 2: Done
## Notes

- Follows task 454 (`kanban/done/454-replace-the-x-ai-ask-client-with-one-open-ai-compatible-target/task.md`).
- Keep operator-trusted host config compatible with local dev endpoints (e.g., `http://localhost:11434/v1` in `user-secrets` or `appsettings.Development.json`).
- Note for implementer: `XaiSpeechToText` (`xai-speech-to-text-server.cs`) still uses `AiChatDefaults.SpeechEndpoint` (`wss://api.x.ai/v1/stt`) separately; do not broaden this task to redesign speech-to-text unless a test touches it.
