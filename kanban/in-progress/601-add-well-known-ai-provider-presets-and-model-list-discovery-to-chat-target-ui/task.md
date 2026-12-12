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
- Review oracle round 1: reviewer (Claude Code, model claude-opus-5-5), effort 3, roster general, turn cap 200; 4 open findings (M1–M4), fix pass requested — 2026-12-12
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 271e1102-0689-45ce-a50e-84ee6beb11b7, max-turns 200, artifacts general.md, merged.md — 2026-12-12T03:07:33Z
- Fix pass (implement-fix-2, Claude Code, model claude-opus-5-5): M1–M4 fixed, evidence recaptured from a live AppHost — 2026-12-12
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session a9b25647-d3d2-421e-bf52-5b24de9e3103, max-turns 500, Done — 2026-12-12T03:18:41Z
- Review oracle round 2: reviewer (Claude Code, model claude-opus-5-5), effort 2, roster general, turn cap 120; M1–M4 re-verified fixed, no new findings, disposition clean — 2026-12-12

## Review

- Round 1: Blocked — open M1, M2, M3, M4
- Round 2: Done
## Notes

- Depends on task 599 so the new `/models` discovery endpoint enforces HTTPS-only and blocks SSRF from day one.
- Important security invariant when loading models with an already-stored key: only reuse the stored site/user key if the normalized requested `Endpoint` equals the stored target's normalized `Endpoint` (otherwise require the user to paste the key for the new endpoint, preventing exfiltration of a stored key to another host).
- Follows task 454 (`kanban/done/454-replace-the-x-ai-ask-client-with-one-open-ai-compatible-target/task.md`).

## Results

Admin → AI and Profile now share one chat-target editor: a well-known HTTPS provider catalog (xAI, OpenAI, OpenRouter, Gemini, Anthropic, Groq, Mistral, DeepSeek) plus Other, Load models from `GET {endpoint}/models`, and a Model field that stays free-text. Persistence is still the canonical endpoint URL; a recognized URL maps back to its preset. Site and user list-models endpoints accept a pasted key, or reuse the stored key only when the normalized endpoint matches, and never return a key. 404/501 and malformed `/models` bodies stay a typed-model path; 401/403 and unreachable hosts surface as load feedback. The `/models` probe completes at response headers and reads at most 1 MiB of a list body (more is treated as malformed) and 4 KiB of a 401/403 body; the save-time key check does not read a 2xx body at all, so a large or slow body cannot fill server memory or block a valid save.

Fix pass (review round 1):

- M1: `ChatTargetProbe` sends with `ResponseHeadersRead`, skips the body on a save-time 2xx, reads a list body up to `MaxListBodyBytes` (over cap → Malformed), and reads a 401/403 body up to `MaxRejectionBodyBytes`. A body read `IOException` is unreachable. New probe tests: oversized list body with and without Content-Length, a 2xx whose body throws when read, and an oversized rejection that is still capped and scrubbed.
- M2: the stored-key API key hint now reads "Leave blank to load models with the stored key for this endpoint. Paste the key again to save."
- M3: `Host_Managed_Target_Refuses_Without_Calling_The_Probe` asserts the 409 HostManaged problem and that the probe saw no endpoint and no key.
- M4: a locked Endpoint shows "Set by the provider. Choose Other to enter a custom endpoint." instead of repeating the URL.

Evidence recaptured from this worktree's AppHost with playwright-cli after `dev db reset` (signed in as first passkey Administrator). The stored-key hint (M2) shows only when a key is stored, and storing one needs a provider that accepts the key, so it is not in a screenshot.

- [evidence/chat-target-editor.png](evidence/chat-target-editor.png) route /Admin/AI principal first passkey Administrator look at the shared ChatTargetEditor: Provider xAI, locked Endpoint https://api.x.ai/v1 with the hint "Set by the provider. Choose Other to enter a custom endpoint.", API key, Load models, and Model grok-4.7
- [evidence/ai-page.png](evidence/ai-page.png) route /Admin/AI principal first passkey Administrator look at Chat target with Provider xAI, the locked-endpoint hint, Load models, and Model grok-4.7
- [evidence/profile-page.png](evidence/profile-page.png) route /Profile principal first passkey Administrator look at the same shared editor (Provider, locked Endpoint hint, API key, Load models, Model) under Chat target with Save chat target

See [evidence/readme.md](evidence/readme.md).

Audit fix (`analyzer-suppressions`): dropped the copied `#:property NoWarn` preambles from the three new co-located runfiles (`chat-target-providers-tests.cs`, `list-chat-target-models-tests.cs`, `list-user-chat-target-models-tests.cs`). Test classes stay internal so CA1707 does not see Jaribu underscores; `FixedKeys` uses a block-body constructor. The files compile and pass without suppressions.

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

Fix pass round 1 gates (this tree):

- `./bin/dev build` — PASS 0 Error(s), 0 Warning(s)
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/agent-chat/chat-target-probe-tests.cs` — PASS 18/18, including the 4 new oversized-body and unread-2xx tests (not a standalone runfile; `dev test <file>` ran the class)
- `./bin/dev test source/container-apps/web/features/agent-chat/list-chat-target-models/list-chat-target-models-tests.cs` — PASS 4/4, including `Host_Managed_Target_Refuses_Without_Calling_The_Probe`
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/admin/ai/chat-target-editor-tests.cs` — PASS 3/3 (covers the edited `ChatTargetEditor.razor`; not a standalone runfile)
- `tests/container-apps/web/web-spa-playwright-tests/chat-target-editor-playwright-tests.cs` — not rerun (asserts no hint text); CI nightly runs it

Audit fix gates (this tree, host `analyzer-suppressions` failure):

- `./bin/dev build` — PASS 0 Error(s), 0 Warning(s)
- `./bin/dev test source/container-apps/web/features/agent-chat/chat-target-providers-tests.cs` — PASS (standalone runfile)
- `./bin/dev test source/container-apps/web/features/agent-chat/list-chat-target-models/list-chat-target-models-tests.cs` — PASS (standalone runfile)
- `./bin/dev test source/container-apps/web/features/agent-chat/list-user-chat-target-models/list-user-chat-target-models-tests.cs` — PASS (standalone runfile)
- `./bin/dev deps check` — skipped (no package reference change)

### Review

- Round 1 (effort 3, roster general): 2 bug, 1 suggestion, 1 nit. All four fixed in the implement-fix-2 pass (see Results).
  - M1 bug: unbounded `/models` body read in `ChatTargetProbe`, now on 2xx too.
  - M2 bug: the API key hint says Save uses the stored key when the field is blank, but Save requires a key.
  - M3 suggestion: no test for the host-managed refusal in the admin list handler.
  - M4 nit: the locked Endpoint hint repeats the URL.
- Round 2 (effort 2, roster general): re-reviewed the fix delta (c1119f757), the recorded fix-pass gates, and all three recaptured screenshots. M1–M4 verified fixed; no new findings.
- Final counts: bug 2 fixed, suggestion 1 fixed, nit 1 fixed; 0 open, 0 wontfix.
- Disposition: **clean** (`review/disposition.md`).
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.
