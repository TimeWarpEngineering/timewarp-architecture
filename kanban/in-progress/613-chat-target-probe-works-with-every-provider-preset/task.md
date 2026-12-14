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

## Goal (implementer restatement)

Make the Ask AI chat-target probe (Load models and Save) talk to each provider in the drop-down the
way that provider expects, and stop calling a provider's 4xx answer "could not be reached".

Acceptance:

- Each `ChatTargetProviders.Preset` carries a required request shape (extra headers, validate
  path, list query, page-after parameter, model-id prefix). The probe looks it up from the
  submitted endpoint. `Other` is the plain OpenAI-compatible shape. One table, no second list.
- Anthropic: `anthropic-version: 2023-06-01` on every call, list asks `limit=1000` and follows
  `has_more` / `last_id` with `after_id`.
- OpenRouter: Save validates against the authenticated `GET {endpoint}/key` (checked 2026-12-14:
  401 with a bogus key; `/models` is public).
- Gemini: the `models/` prefix is stripped from listed ids (chat completions take the bare id).
- Site and User chat completions send the same preset headers.
- Probe status mapping: 401/403 → "rejected the API key" with the scrubbed body (unchanged); any
  other 4xx → a new "refused the request" problem with the scrubbed body; 404/501 on list → not
  supported; 3xx → blocked; 5xx, timeout, transport → unreachable. Save stores nothing on failure.
- Jaribu tests cover headers, OpenRouter validate URL, Anthropic limit/paging, status mapping,
  Gemini prefix, chat-completion headers, and a guard that every non-Other preset has a shape.

## Checklist

- [x] Per-preset request shape on `ChatTargetProviders.Preset` (headers, validate URL, list params)
- [x] Probe resolves the preset from the endpoint and applies it; Other unchanged
- [x] OpenRouter validates the key against an authenticated endpoint
- [x] Anthropic: `anthropic-version` header and full model list (limit / pagination)
- [x] Chat-completion clients apply the same preset headers (or Design records why not)
- [x] Provider 4xx → provider problem with the scrubbed message; unreachable only for transport/timeout/5xx
- [x] Problem titles/details updated (`user-chat-target-problems-application.cs`, copy contracts)
- [x] Gemini id format checked and handled or recorded
- [x] Jaribu tests: per-preset headers/URL, status mapping, every-preset-has-a-shape guard
- [ ] Manual check: Load models + Save with a real Anthropic key in the Ask AI form (needs Steven's key; not run in the walk)

## Session

- Created: ses_d8d1e46adffeZvPMpmoNQS3iQf (2026-12-14)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session bd19d348-9c68-4447-8289-15c7697c5519, max-turns 500, Done — 2026-12-14T05:13:08Z
- Review oracle: reviewed by general (grok, model Grok 4.7), session 01a272f8-1833-7bd2-a063-20bc142a25af, max-turns 200, effort 3, roster general, clean — 2026-12-14
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a272f8-1833-7bd2-a063-20bc142a25af, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-14T05:21:21Z

## Review

- Round 1: Done

## Notes

- Found while Steven tried to use his Anthropic key in Ask AI: "Load models" said "The provider
  could not be reached. Enter a model id." The UI shows that because `SendModelsAsync` only sends
  Bearer and Anthropic answers 400 for the missing `anthropic-version` header.
- Relevant files: `features/agent-chat/chat-target-probe-server.cs`,
  `chat-target-providers-contracts.cs`, `user-chat-target-problems-application.cs`,
  `chat-target-model-list-copy-contracts.cs`, `site-chat-target-application.cs`, the outbound
  client (`ChatTargetOutbound`), and the tests beside them (`chat-target-providers-tests.cs`,
  `user-chat-target-tests.cs`).

## Results

The chat-target probe now talks to every provider preset the way that provider expects. Each
`ChatTargetProviders.Preset` takes a required `ChatTargetRequestShape` (extra headers, validate
path, list query, page-after parameter, model-id prefix), and `ChatTargetProviders.ShapeFor`
resolves it from the submitted endpoint; `Other` keeps the plain OpenAI-compatible shape.
Anthropic sends `anthropic-version: 2023-06-01`, lists with `limit=1000`, and follows
`has_more` / `last_id` with `after_id` (capped at 10 pages). OpenRouter validates a key against the
authenticated `GET {endpoint}/key` (its `/models` is public; `/key` answered 401 to a bogus key on
2026-12-14). Gemini's `models/` id prefix is stripped so the picker holds the id chat completions
take. Site, User, and Host chat completions add the same preset headers through a pipeline policy
(`ChatTargetRequestHeadersPolicy`). A provider 4xx is no longer "could not be reached": 401/403
stay "The provider rejected the API key", any other 4xx is the new `ProviderRefused` ("The provider
refused the request") with the provider body scrubbed (key removed, capped, flattened); 404/501 on
Load models stay "not supported"; only transport failures, timeouts, and 5xx are unreachable. Save
still stores nothing on any failure. SSRF rules and the key-never-in-URL/log rule are unchanged.

Gates (this tree):

- `./bin/dev build` — PASS, 0 errors, 0 warnings.
- `./bin/dev test` (one call, four files) — PASS:
  - `source/container-apps/web/features/agent-chat/chat-target-providers-tests.cs` (runfile) — 16/16 passed.
  - `tests/container-apps/web/web-server-integration-tests/features/agent-chat/chat-target-probe-preset-tests.cs` (new) — 26/26 passed.
  - `tests/container-apps/web/web-server-integration-tests/features/agent-chat/chat-target-outbound-tests.cs` — 21/21 passed.
  - `tests/container-apps/web/web-server-integration-tests/features/agent-chat/chat-target-probe-tests.cs` (unchanged; covers the probe) — 18/18 passed.
- `./bin/dev deps check` — not run: no package reference changed.
- No UI file changed (no .razor/.css/.ts), so no screenshot evidence.

Not done in the walk: the manual check with a real Anthropic key (no key available here). A live
curl with a bogus key against `https://api.anthropic.com/v1/models?limit=1000` plus
`anthropic-version` answered 401 `authentication_error`, which the probe now shows as "The provider
rejected the API key" with that message.

Review disposition: clean. Round 1, effort 3, roster general. Counts: bug 0 open / 0 fixed / 0
wontfix, suggestion 0 / 0 / 0, nit 0 / 0 / 0. Final open count 0. No misread between the goal
restatement and the task. The reviewer did not re-run build, test, or audit. Paths:
`review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`,
`review/disposition.md`.

### How to validate

Smoke:

1. `./bin/dev build`
2. `./bin/dev test source/container-apps/web/features/agent-chat/chat-target-providers-tests.cs tests/container-apps/web/web-server-integration-tests/features/agent-chat/chat-target-probe-preset-tests.cs tests/container-apps/web/web-server-integration-tests/features/agent-chat/chat-target-outbound-tests.cs tests/container-apps/web/web-server-integration-tests/features/agent-chat/chat-target-probe-tests.cs`
3. Manual: `dev run`, open Profile (or Admin → AI) → Ask AI chat target, pick Anthropic, paste a
   real `sk-ant-…` key, click **Load models**, pick a model, **Save**, then ask a question.

Expect:

- Build and all four test files pass.
- Anthropic: Load models fills the full Claude model list; Save succeeds; chat answers.
- A wrong xAI or Gemini key shows the provider's message ("Incorrect API key provided…" /
  "Please pass a valid API key") titled "The provider refused the request", not "could not be reached".
- A wrong OpenRouter key is refused at Save ("The provider rejected the API key").

## Parked

2026-12-14 at merge: PR #818 CI is red; refusing merge. check 'ci (fast)' (run 49218932610) concluded failure.

No failing command output.
