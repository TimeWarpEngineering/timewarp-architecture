# Replace the xAI Ask client with one OpenAI-compatible target

## Description

Ask (`AgentAsk` / Ctrl-K Ask) talks to the model through `OpenAIClient` and a base URL, but the options, secrets, bring-your-own-key policy, Admin → AI page, Profile section, probe, error copy, `dev run` preflight, and docs are all named and worded as xAI. Replace that surface with one chat target: endpoint, model, and API key. A host, a site admin, and a signed-in user each supply those three fields. The winning target is sent as a Bearer chat-completions call. This is the template. Delete the `XAI` names. Do not dual-read old keys, old secret purposes, or old site-settings JSON.

Voice stays the xAI streaming speech socket on its own constant URL. It does not read the chat endpoint.

## Propagation

likely

## Requirements

1. One options type, section `AI`, replaces `XaiChatOptions` / `XaiChatDefaults`. Keys: `AI:ApiKey`, `AI:Endpoint` (default `https://api.x.ai/v1`), `AI:Model` (default `grok-4.7`). Move `UseFakeUpstream`, `EnableSensitiveTelemetry`, `RecordChats`, `PrivacyNotice`, `PrivacyUrl`, and `StarterPrompts` onto that same section. A blank host endpoint or model uses those defaults. The host tier is set only when `AI:ApiKey` is non-whitespace. The defaults are the quickstart upstream, not a second client.
2. The chat factory stays `OpenAIClient` with `ApiKeyCredential` and `OpenAIClientOptions.Endpoint`, then `GetChatClient(model).AsIChatClient()`. Rename `IXaiChatClientFactory` / `OpenAiXaiChatClientFactory` off `Xai`. Ask keeps `GetResponseAsync`. Do not move onto the Responses API. Do not add an Azure `api-key` header or an `api-version` query.
3. Precedence is unchanged in order and changed in payload. The resolver returns one target: endpoint, model, api key, origin (`Host`, `User`, `Site`, `None`), and bring-your-own-key mode. Host wins in every mode when the host key is set, and that turn uses the host endpoint and model. Otherwise `Allow` uses the user target, then the site target. `Required` uses the user target and does not fall back. `Off` uses the site target and hides Profile. A missing settings read still fails closed as `Required`.
4. Rename `XaiByokMode` to `AiByokMode` on site settings (`Allow` / `Required` / `Off`, `Allow` remains the zero value). The JSON field is `aiByokMode`. Do not read `xaiByokMode`.
5. A site target and a user target are each one protected-secret row. The protected payload is JSON `{"endpoint","model","apiKey"}`. The key is never a response field and never a log field. Endpoint and model are returned on status after a successful unprotect. Names and purposes:
   - Site name `site.chat.api-key`, purpose `TimeWarp.Architecture.ChatApiKey`.
   - User name `user.{principalId:D}.chat.api-key`, purpose `TimeWarp.Architecture.ChatApiKey.User:{principalId:D}`.
   - `dotnet new` still rewrites the `TimeWarp.Architecture` literal. Do not unprotect `TimeWarp.Architecture.XaiApiKey` or `site.xai.api-key` / `user.{id}.xai.api-key`.
6. Set validation, site and user, rejects the whole write when any field fails. Api key: trimmed, 8 to 512 characters, no whitespace. Endpoint: absolute `http` or `https` URI, no userinfo, query, or fragment; store it without a trailing slash. Model: trimmed, 1 to 128 characters, no whitespace. The validator message does not echo the submitted key.
7. Before save, probe `GET {endpoint}/models` with `Authorization: Bearer {apiKey}` and a 10 second budget. 2xx accepts. 401 and 403 return scrubbed provider text, capped, with the key removed. Any other failure does not save. Scrub fallback copy is "The provider rejected the API key."
8. Replace the xAI admin and profile contracts in `source/container-apps/web/features/agent-chat/`. Same authorization as today (`settings.write` for the site, `profile.write` for the user, identity-session and mock-identity-session only). New routes and operation ids:
   - `GET`/`PUT`/`DELETE api/admin/ai/chat-target` — `chat-target.get`, `chat-target.set`, `chat-target.clear`.
   - `GET`/`PUT`/`DELETE api/users/current/chat-target` — `user-chat-target.get`, `user-chat-target.set`, `user-chat-target.clear`.
   - Set body: `endpoint`, `model`, `apiKey`. Put stays `IIdempotentCommand`. Clear stays delete. Response status adds `endpoint` and `model` and still has no key. Host-managed site status still leaves `suffix` null. `GetAgentChatConfiguration` stays `GET api/agent-chat/configuration`. Its copy says the chat API, not xAI. `Model` is the resolved model. Do not add the upstream URL or the key. `SetupCommand` sets `AI:ApiKey`. `SetupHint` names `AI__ApiKey` outside Development.
9. Admin → AI (`AiPage.razor`) and Profile (`ProfilePage.razor`) edit endpoint, model, and key for the site and user targets. The bring-your-own-key select binds `UpdateAiByokMode`. When the host key is set, the select is the saved label and the site form is read-only, same as today. The key input stays a password field and page-local. State never holds the key. Rename `XaiApiKeyState` / `UserXaiApiKeyState`, their action sets, and the `data-qa` tokens off `Xai` (`ChatApiKeyInput`, `ChatApiKeySave`, `ChatApiKeyClear`, `ChatEndpointInput`, `ChatModelInput`, and the `UserChat*` twins). `AuthenticationPage.razor` and the site-settings command follow `AiByokMode`.
10. Error classification stays on HTTP status and the JSON body. Read `code`, `error` (string or object), `error.code`, `error.message`, and `error.type`. `insufficient_quota` counts as credits exhausted, along with the existing credit / spending-limit words. Copy says "the API key" and "the provider." It does not say "xAI" or "your team." Whose key was used still chooses the sentence, including the Profile hint when the mode is `Allow`.
11. Speech (`XaiSpeech`, `XaiSpeechToText`) keeps `https://api.x.ai/v1` as its own constant and rewrites that constant to `wss`. The Bearer value is the resolved chat API key. It does not read `AI:Endpoint`. Do not add speech settings and do not hide the microphone.
12. `dev run` preflight warns when `AI:ApiKey` is unset. The Development command is `dotnet user-secrets set "AI:ApiKey" "<your-api-key>"` with the web-server user-secrets id. Update `readme.md`, `skills/tw-blazor/SKILL.md`, and `skills/tw-deploy/SKILL.md` to the `AI` keys and the two defaults. No `XAI:ApiKey`, `XAI:Model`, `XAI:Endpoint`, or `XaiApiKey` remains under `source/`, `tools/`, `skills/`, or `tests/`.
13. Update the co-located Jaribu tests and the Playwright coverage (`ask-*-playwright-tests.cs`, `clear-xai-api-key-playwright-tests.cs`, and the Profile key tests) to the new names. Add one test that a non-default endpoint and model are what the factory receives for a site target and for a user target. Run `dev regenerate-generated` and commit the result when an `[ApiRoute]` change rewrites `goldens/ingress`.

## Goal (implementer restatement)

Ask stops being an "xAI" feature and becomes "one OpenAI-compatible chat target". A target is
three values: endpoint, model, API key. The host (configuration section `AI`), a site admin
(Admin → AI) and a signed-in user (Profile) can each supply one. The resolver picks one target
per turn with the existing host → user/site precedence, and the chat factory builds an
`OpenAIClient` for that target's endpoint and model. Every `Xai`/`XAI` name on that surface goes
away with no compatibility reads. Speech keeps its fixed xAI URL and only borrows the resolved key.

Acceptance:

- `AI:ApiKey`, `AI:Endpoint` (default `https://api.x.ai/v1`), `AI:Model` (default `grok-4.7`) and
  the other Ask options bind from `AI`. A blank host endpoint or model falls back to the defaults.
- The resolver returns endpoint, model, key, origin and mode. Host wins whenever `AI:ApiKey` is set.
  `Allow` → user then site, `Required` → user only, `Off` → site only. Unreadable mode → `Required`.
- Site and user targets are one protected row each holding JSON `{endpoint, model, apiKey}` under
  `site.chat.api-key` / `user.{id}.chat.api-key` and the `ChatApiKey` purposes. Status returns
  endpoint and model, never the key.
- Set validates all three fields (whole write rejected on any failure), probes `GET {endpoint}/models`
  with the submitted key before saving, and stores the endpoint without a trailing slash.
- New routes/operation ids `api/admin/ai/chat-target` (`chat-target.*`) and
  `api/users/current/chat-target` (`user-chat-target.*`), same authorization.
- `AiByokMode` replaces `XaiByokMode` (JSON `aiByokMode`, DB column renamed by a migration).
- Admin → AI and Profile edit endpoint, model and key; key stays a page-local password field.
- Failure classification reads `code`, `error`, `error.code`, `error.message`, `error.type`;
  `insufficient_quota` is credits exhausted; copy says "the API key" / "the provider".
- Speech opens `wss://api.x.ai/v1/stt` regardless of `AI:Endpoint`.
- Preflight, readme and skills use `AI:ApiKey`; tests are renamed and a new test proves a
  non-default endpoint and model reach the factory for a site and a user target.
- `./bin/dev build` is 0 warnings, 0 errors.

## Checklist

- [ ] Replace `XAI` options, defaults, factory, upstream, resolver, and probe with the `AI` chat target
- [ ] Store site and user targets as protected JSON (endpoint, model, api key) under the new names and purposes
- [ ] Rename `AiByokMode`, the chat-target contracts, and `GetAgentChatConfiguration` copy
- [ ] Admin → AI and Profile edit endpoint, model, and key through state actions
- [ ] Point speech at its own xAI URL
- [ ] Update preflight, readme, and skills
- [ ] Update Jaribu and Playwright tests, including a non-xAI endpoint on the factory
- [ ] `./bin/dev build` is 0 warnings and 0 errors
- [ ] Record `## Results`

## Notes

- Slice: stay in `source/container-apps/web/features/agent-chat/` and the existing Admin → AI and Profile pages. Site settings stay in `source/libraries/timewarp-identity/settings/`. No new slice.
- The browser relay stays `RelayChatClient`. The key and the endpoint stay on the server.
- Related, not a dependency: task 453 (voice). Tasks 447, 444, and 446 (Ask turn behavior).

## Not in scope

- Reading or migrating `XAI:*`, `xaiByokMode`, or the old Data Protection purposes.
- Azure OpenAI (`api-key` header, deployment URL, `api-version`).
- Anthropic's native Messages API. An Anthropic key works only through an OpenAI-compatible base URL and a Claude model id.
- The Responses API.
- A speech key, a speech endpoint setting, or hiding dictation when the chat target is not xAI.
- A provider catalog or a model allow-list.

## Session

- Spec: 01a25673-80c5-73d0-bfca-507df8e9b5e2 (2026-12-09)

## Results (required before done)

[What landed, the new type and route names, and the test outcome.]

### How to validate (required before done)

**Smoke** — from the task worktree:

```bash
rg -n "XAI:|XaiApiKey|XaiByok|xai-api-key" source tools skills tests
./bin/dev build
```

**Expect**:

- The search prints no matches.
- `AI:Endpoint` defaults to `https://api.x.ai/v1` and `AI:Model` defaults to `grok-4.7`.
- Admin → AI and Profile save endpoint, model, and key, and a later Ask turn uses that triple.
- A host `AI:ApiKey` wins over a stored site or user target.
- Speech opens `wss://api.x.ai/v1/stt` even when `AI:Endpoint` is something else.
- Build is 0 warnings and 0 errors.

**Automated gate**:

```bash
./bin/dev test --project web-server-integration-tests --filter-class Chat
./bin/dev test --project web-spa-integration-tests --filter-class Chat
```

Name the Playwright class filter in `## Results` after the renamed files exist. CI runs Playwright nightly.
