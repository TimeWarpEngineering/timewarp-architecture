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

- [ ] Add shared well-known OpenAI-compatible provider preset catalog and URL-to-preset lookup in `agent-chat` contracts
- [ ] Extend `ChatTargetProbe` to parse `/models` responses and add site/user model-discovery endpoints (never sending a stored key to a mismatched endpoint)
- [ ] Build shared Blazor chat-target editor component (provider preset + Other, Load models, searchable Model input with free-text fallback) and wire it into `AiPage.razor` and `ProfilePage.razor`
- [ ] Align "chat target" vs. "API key" copy across Admin → AI, Profile, and `AgentAsk.razor` / `AiByokCopy`
- [ ] Add unit, endpoint, and component tests for preset mapping, `/models` parsing and error modes, stored-key endpoint-match guard, and Admin/Profile UI flows
- [ ] Verify build, tests, and `ganda repo audit`

## Session

- Created: 17000 (2026-12-11)

## Notes

- Depends on task 599 so the new `/models` discovery endpoint enforces HTTPS-only and blocks SSRF from day one.
- Important security invariant when loading models with an already-stored key: only reuse the stored site/user key if the normalized requested `Endpoint` equals the stored target's normalized `Endpoint` (otherwise require the user to paste the key for the new endpoint, preventing exfiltration of a stored key to another host).
- Follows task 454 (`kanban/done/454-replace-the-x-ai-ask-client-with-one-open-ai-compatible-target/task.md`).
