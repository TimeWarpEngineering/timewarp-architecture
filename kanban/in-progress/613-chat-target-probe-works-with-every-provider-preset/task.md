# Chat target probe works with every provider preset

## Description

The Ask AI chat target form (profile and admin) checks a key and loads models through
`ChatTargetProbe` (`source/container-apps/web/features/agent-chat/chat-target-probe-server.cs`).
It sends one request shape to every provider: `GET {endpoint}/models` with
`Authorization: Bearer <key>`. The providers in the `ChatTargetProviders.All` drop-down
(`chat-target-providers-contracts.cs`) don't share one convention. So **Load models** and **Save**
fail or give wrong answers for several presets. Every unexpected status shows as "The provider could
not be reached", which hides the real error.

Fix it for **every preset in the drop-down**, not only Anthropic, and stop reporting provider
errors as "unreachable".

### Evidence (reproduced 2026-12-14 with curl)

With a valid Anthropic key (the same `sk-ant-…` key OpenCode uses):

| Request | Result |
|---|---|
| `GET https://api.anthropic.com/v1/models`, Bearer only (what the probe sends) | **400** `"anthropic-version: header is required"`, shown as "could not be reached" |
| Same + `anthropic-version: 2023-06-01` | 200, `data[].id` list |
| `x-api-key` + `anthropic-version` | 200 |
| `POST https://api.anthropic.com/v1/chat/completions`, Bearer only | 200, so chat completions already work; only the probe is broken |

With a bogus key `Authorization: Bearer bogus` against each preset's `/models`:

| Preset | Status | Body |
|---|---|---|
| xAI `https://api.x.ai/v1` | **400** | `{"code":"invalid-argument","error":"Incorrect API key provided…"}` |
| Google Gemini `…/v1beta/openai` | **400** | `{"error":{"code":400,"message":"Please pass a valid API key","status":"INVALID_ARGUMENT"}}` |
| OpenAI | 401 | invalid_api_key |
| Groq | 401 | invalid_api_key |
| Mistral | 401 | `{"detail":"Invalid API Key"}` |
| DeepSeek | 401 | authentication_error |
| OpenRouter `https://openrouter.ai/api/v1` | **200 with no key at all** | `/models` is public, so validation accepts any key |
| Anthropic | 400 (missing header, see above) | |

So today:

- **Anthropic**: Load models and Save always fail with "could not be reached", even with a valid key.
- **xAI, Gemini**: a wrong key shows "could not be reached" instead of the provider's message.
- **OpenRouter**: Save accepts a wrong key, and the user only finds out at chat time.

## Requirements

1. **Provider-specific request shape, from the preset.** Give each `ChatTargetProviders.Preset` what
   the probe needs to talk to it. At least:
   - extra request headers (Anthropic: `anthropic-version: 2023-06-01`);
   - the URL used to **validate a key** when `/models` doesn't check auth (OpenRouter: an
     authenticated endpoint such as `GET {endpoint}/key`; confirm the current OpenRouter API);
   - list query parameters where the provider pages results (Anthropic `/v1/models` pages at a
     default `limit` of 20 with `has_more` / `last_id`: request `limit=1000` and/or follow pages).
   The probe resolves the preset from the submitted endpoint (`ChatTargetProviders.MatchId`). `Other`
   keeps today's plain OpenAI-compatible behavior. One table drives the probe; nothing keeps a second
   per-provider list in sync by hand.
2. **Same shape for chat completions.** Check whether the Site and User chat-completion clients
   (they share `ChatTargetOutbound`) need the same per-preset headers. Anthropic's
   `/v1/chat/completions` accepted Bearer-only on 2026-12-14. Apply the preset headers there too if
   that is harmless, so the probe and chat never disagree.
3. **Provider errors are not "unreachable".** In `RejectionOrFailure` and the matching
   `ValidateAsync` / `ListModelsAsync` paths, a provider **4xx** response (400, 401, 403, 422, …)
   returns a provider problem with the scrubbed provider message (same `Scrub`: key removed, capped,
   flattened). That covers both "bad key" (xAI/Gemini 400) and "bad request" (missing header). Read
   the 4xx body with the existing `MaxRejectionBodyBytes` cap. Keep 404/501 as "list not supported"
   for Load models. "Could not be reached" stays for transport failures, timeouts and 5xx only. Update
   `UserChatTargetProblems` titles and details so a rejection is not titled "could not be reached".
   Save still saves nothing on any failure.
4. **Model list correctness per preset.** Parsing `data[].id` stays the shared default. Note in the
   Design region any preset whose ids need handling (for example Gemini's OpenAI-compatible list may
   return ids prefixed `models/`; check that the id it returns is the one chat completions accepts).
5. **Tests (Jaribu).** Probe tests with a fake handler that check, per preset: the headers sent, the
   validate URL (OpenRouter), Anthropic pagination/limit, and status mapping (400 with body → provider
   problem with scrubbed message; 401/403 unchanged; 5xx/timeout → unreachable; 404/501 on list →
   not supported). Add a test that every preset in `ChatTargetProviders.All` (except Other) has an
   explicit request-shape entry, so adding a preset without one fails the build.
6. Keep the SSRF rules (`ChatTargetOutbound`: no redirects, blocked IPs) and the never-log /
   never-in-URL key rule. Update the Purpose and Design regions of the touched files.

## Checklist

- [ ] Per-preset request shape on `ChatTargetProviders.Preset` (headers, validate URL, list params)
- [ ] Probe resolves the preset from the endpoint and applies it; Other unchanged
- [ ] OpenRouter validates the key against an authenticated endpoint
- [ ] Anthropic: `anthropic-version` header and full model list (limit / pagination)
- [ ] Chat-completion clients apply the same preset headers (or Design records why not)
- [ ] Provider 4xx → provider problem with the scrubbed message; unreachable only for transport/timeout/5xx
- [ ] Problem titles/details updated (`user-chat-target-problems-application.cs`, copy contracts)
- [ ] Gemini id format checked and handled or recorded
- [ ] Jaribu tests: per-preset headers/URL, status mapping, every-preset-has-a-shape guard
- [ ] Manual check: Load models + Save with a real Anthropic key in the Ask AI form

## Session

- Created: ses_d8d1e46adffeZvPMpmoNQS3iQf (2026-12-14)

## Notes

- Found while Steven tried to use his Anthropic key in Ask AI: "Load models" said "The provider
  could not be reached. Enter a model id." The UI shows that because `SendModelsAsync` only sends
  Bearer and Anthropic answers 400 for the missing `anthropic-version` header.
- Relevant files: `features/agent-chat/chat-target-probe-server.cs`,
  `chat-target-providers-contracts.cs`, `user-chat-target-problems-application.cs`,
  `chat-target-model-list-copy-contracts.cs`, `site-chat-target-application.cs`, the outbound
  client (`ChatTargetOutbound`), and the tests beside them (`chat-target-providers-tests.cs`,
  `user-chat-target-tests.cs`).
