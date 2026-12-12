# Require explicit endpoint and model alongside host AI API key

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

- [ ] Remove silent xAI endpoint/model fallback from `HostChatTarget.From(AiChatOptions)` and enforce complete host triplet validation
- [ ] Add clear startup / options validation when `AI:ApiKey` is configured without `AI:Endpoint` or `AI:Model`
- [ ] Update `AiChatDefaults` setup hints and `tools/dev-cli/services/ai-preflight.cs` to cover `AI:Endpoint`, `AI:Model`, and `AI:ApiKey`
- [ ] Update host-managed notices in `AiPage.razor`, `ProfilePage.razor`, and `AgentAsk.razor` to reflect the full host chat target (displaying host endpoint and model, never the key)
- [ ] Update existing tests and add coverage for complete host targets, partial/missing `AI:Endpoint` or `AI:Model`, non-xAI host endpoints, and host-managed UI state
- [ ] Verify build, tests, and `ganda repo audit`

## Session

- Created: 13345 (2026-12-11)

## Notes

- Follows task 454 (`kanban/done/454-replace-the-x-ai-ask-client-with-one-open-ai-compatible-target/task.md`).
- Keep operator-trusted host config compatible with local dev endpoints (e.g., `http://localhost:11434/v1` in `user-secrets` or `appsettings.Development.json`).
- Note for implementer: `XaiSpeechToText` (`xai-speech-to-text-server.cs`) still uses `AiChatDefaults.SpeechEndpoint` (`wss://api.x.ai/v1/stt`) separately; do not broaden this task to redesign speech-to-text unless a test touches it.
