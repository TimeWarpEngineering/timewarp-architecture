# Add well-known AI provider presets and model-list discovery to chat target UI

## Description

Both `Admin → AI` (`source/container-apps/web/projects/web-spa/features/admin/ai/pages/AiPage.razor`) and `Profile` (`source/container-apps/web/projects/web-spa/features/profiles/pages/ProfilePage.razor`) currently require typing a raw OpenAI-compatible `Endpoint` URL and exact `Model` ID by hand. Meanwhile, `ChatTargetProbe` (`source/container-apps/web/features/agent-chat/chat-target-probe-server.cs`) already calls `GET {endpoint}/models` with the submitted API key on save, but discards the returned model list.

Add a curated selection of well-known public HTTPS OpenAI-compatible providers (with **Other** for custom user-hosted or gateway endpoints), query `GET {endpoint}/models` from the backend to populate a searchable model picker with free-text fallback, and unify the Admin → AI and Profile chat-target forms behind one consistent component and terminology.

## Propagation

likely

## Depends on

- 599

## Requirements

- **Well-known provider presets + "Other":**
  - Define a shared catalog of well-known public HTTPS OpenAI-compatible providers in `source/container-apps/web/features/agent-chat/` contracts, including:
    - xAI (`https://api.x.ai/v1`)
    - OpenAI (`https://api.openai.com/v1`)
    - OpenRouter (`https://openrouter.ai/api/v1`)
    - Google Gemini (`https://generativelanguage.googleapis.com/v1beta/openai`)
    - Anthropic (`https://api.anthropic.com/v1`)
    - Groq (`https://api.groq.com/openai/v1`)
    - Mistral (`https://api.mistral.ai/v1`)
    - DeepSeek (`https://api.deepseek.com/v1`)
    - **Other** (custom public `https://` endpoint for user-hosted AI, Azure OpenAI, LiteLLM, vLLM, proxies, etc.)
  - Do not add `localhost` / local Ollama presets to the UI (public `https://` only per task 599).
  - Persist the canonical normalized **Endpoint URL** (not only a provider enum). When loading an existing target in the UI, map a recognized normalized URL back to its preset and fall back to **Other** with the stored URL displayed.
- **Backend model-list discovery (`GET {endpoint}/models`):**
  - Extend `IChatTargetProbe` / `ChatTargetProbe` (reusing the SSRF-safe `HttpClient` from task 599) to parse OpenAI-compatible `{ "data": [{ "id": "..." }] }` responses and return a sorted, deduplicated list of model IDs.
  - Add contract/endpoint(s) (respecting existing `identity-session` / `mock-identity-session` auth and policies: `settings.write` for Admin, `profile.write` with `AiByokMode != Off` for Profile) so the UI can request models for a chosen endpoint:
    - Accept an optional newly pasted API key in the request body; when omitted, fall back to the caller's already-stored site or user API key (only when the requested endpoint matches the stored target's endpoint, so a stored key is never sent to a different host!). Never return any API key to the browser.
    - Gracefully handle providers that require a key before listing models (`401`/`403`), endpoints that do not implement `/models` (`404`/`501`), malformed payloads, and unreachable hosts without blocking manual model entry.
- **Shared chat-target editor UI and consistent copy:**
  - Build a reusable Blazor component (following `tw-blazor` and `tw-blazor-css-strategy`) shared by `Admin → AI` (`AiPage.razor`) and `Profile` (`ProfilePage.razor`):
    - **Provider** selector (well-known presets + **Other**). Picking a preset populates the endpoint (displaying the endpoint URL cleanly); picking **Other** unlocks the editable `https://` Endpoint input.
    - **API key** password input (kept component-local, never pre-populated from the server).
    - **Load models** action (which also gives immediate live connection/key feedback before saving).
    - **Model** searchable combobox/picker populated from `/models` that always allows manual free-text entry (handles proxies without `/models`, model aliases, and non-chat models returned by providers).
  - Align copy across `AiPage.razor`, `ProfilePage.razor`, `AgentAsk.razor`, and `AiByokCopy` so "chat target" vs. "API key" wording is clear and consistent.

## Checklist

- [x] Add shared well-known OpenAI-compatible provider preset catalog and URL-to-preset lookup in `agent-chat` contracts
- [x] Extend `ChatTargetProbe` to parse `/models` responses and add site/user model-discovery endpoints (never sending a stored key to a mismatched endpoint)
- [x] Build shared Blazor chat-target editor component (provider preset + Other, Load models, searchable Model input with free-text fallback) and wire it into `AiPage.razor` and `ProfilePage.razor`
- [x] Align "chat target" vs. "API key" copy across Admin → AI, Profile, and `AgentAsk.razor` / `AiByokCopy`
- [x] Add unit, endpoint, and component tests for preset mapping, `/models` parsing and error modes, stored-key endpoint-match guard, and Admin/Profile UI flows
- [x] Verify build, tests, and `ganda repo audit`

## Goal (implementer restatement)

Admins and people on Profile still type a raw OpenAI-compatible endpoint URL and model id. The save probe already hits `GET {endpoint}/models` and throws the list away. This task adds a shared well-known HTTPS provider catalog (plus Other), backend model-list discovery that never sends a stored API key to a different host, and one chat-target editor used by Admin → AI and Profile, with consistent copy.

Acceptance: persist the canonical endpoint URL and map it back to a preset on load; list models from `/models` with pasted-key or same-endpoint stored-key auth; surface 401/403/404/501/malformed/unreachable as non-blocking load feedback; shared editor has Provider, API key, Load models, and a searchable Model field with free-text; copy on Admin, Profile, AgentAsk, and AiByokCopy distinguishes chat target from API key; tests cover preset mapping, parsing, key-host match, and both UI flows.

## Session

- Created: 17000 (2026-12-11)
- Implement oracle: implemented by implementer-cursor (cursor, vendor unknown, model cursor-grok-4.6-high), session 64b98a54-dd87-41ba-b364-2ba73399ef56, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-12T03:01:46Z
- Evidence recapture: live `aspire start` + playwright-cli (`chat-target-editor.png`, `ai-page.png`, `profile-page.png`) — 2026-12-12
- Implement oracle: implemented by implementer-cursor (cursor, vendor unknown, model cursor-grok-4.6-high, response model Grok 4.6 High), session f1acdd94-58b4-4458-ba0c-42d17760d234, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-12T03:05:02Z

## Notes

- Depends on task 599 so the new `/models` discovery endpoint enforces HTTPS-only and blocks SSRF from day one.
- Important security invariant when loading models with an already-stored key: only reuse the stored site/user key if the normalized requested `Endpoint` equals the stored target's normalized `Endpoint` (otherwise require the user to paste the key for the new endpoint, preventing exfiltration of a stored key to another host).
- Follows task 454 (`kanban/done/454-replace-the-x-ai-ask-client-with-one-open-ai-compatible-target/task.md`).

## Results

Admin → AI and Profile now share one chat-target editor: a well-known HTTPS provider catalog (xAI, OpenAI, OpenRouter, Gemini, Anthropic, Groq, Mistral, DeepSeek) plus Other, Load models from `GET {endpoint}/models`, and a Model field that stays free-text. Persistence is still the canonical endpoint URL; a recognized URL maps back to its preset. Site and user list-models endpoints accept a pasted key, or reuse the stored key only when the normalized endpoint matches, and never return a key. 404/501 and malformed `/models` bodies stay a typed-model path; 401/403 and unreachable hosts surface as load feedback.

No product change: evidence recapture only; product work was already on the branch.

Evidence recaptured from this worktree's AppHost with playwright-cli (signed in as first passkey Administrator):

- [evidence/chat-target-editor.png](evidence/chat-target-editor.png) route /Admin/AI principal first passkey Administrator look at the shared ChatTargetEditor: Provider xAI, locked Endpoint https://api.x.ai/v1, API key, Load models, and Model grok-4.7
- [evidence/ai-page.png](evidence/ai-page.png) route /Admin/AI principal first passkey Administrator look at Chat target with Provider xAI, Load models, and Model grok-4.7
- [evidence/profile-page.png](evidence/profile-page.png) route /Profile principal first passkey Administrator look at the same shared editor (Provider, Endpoint, API key, Load models, Model) under Chat target

See [evidence/readme.md](evidence/readme.md).

### How to validate

Smoke: `./bin/dev build`; `./bin/dev test` of the files listed below; open Admin → AI and Profile, pick a provider, Load models (or type a model id when the list is empty).

Expect: a stored key is sent to `/models` only when the requested endpoint matches; a different host requires a pasted key; the editor never shows a stored key; localhost is not in the catalog; Save still works with a typed model id.

- `./bin/dev build` — PASS 0 Error(s), 0 Warning(s)
- `./bin/dev test source/container-apps/web/features/agent-chat/chat-target-providers-tests.cs` — PASS
- `./bin/dev test source/container-apps/web/features/agent-chat/list-chat-target-models/list-chat-target-models-tests.cs` — PASS
- `./bin/dev test source/container-apps/web/features/agent-chat/list-user-chat-target-models/list-user-chat-target-models-tests.cs` — PASS
- `./bin/dev test source/container-apps/web/features/agent-chat/chat-target-status-tests.cs` — PASS
- `./bin/dev test source/container-apps/web/features/agent-chat/get-agent-chat-configuration/get-agent-chat-configuration-tests.cs` — PASS
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/agent-chat/chat-target-probe-tests.cs` — PASS (not a standalone runfile; `dev test <file>` ran the class)
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/agent-chat/ai-chat-telemetry-tests.cs` — PASS (not a standalone runfile; `dev test <file>` ran the class)
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/admin/ai/chat-target-editor-tests.cs` — PASS (not a standalone runfile; `dev test <file>` ran the class)
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/ask-starter-prompts-tests.cs` — PASS (not a standalone runfile; `dev test <file>` ran the class)
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/ask-turn-error-tests.cs` — PASS (not a standalone runfile; `dev test <file>` ran the class)
- `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/chat-target-editor-playwright-tests.cs` — PASS (not a standalone runfile; `dev test <file>` ran the class)
- `./bin/dev deps check` — skipped (no package reference change)
- `ganda repo audit` — host audit step after push
