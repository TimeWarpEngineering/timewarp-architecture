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

- [x] Replace `XAI` options, defaults, factory, upstream, resolver, and probe with the `AI` chat target
- [x] Store site and user targets as protected JSON (endpoint, model, api key) under the new names and purposes
- [x] Rename `AiByokMode`, the chat-target contracts, and `GetAgentChatConfiguration` copy
- [x] Admin → AI and Profile edit endpoint, model, and key through state actions
- [x] Point speech at its own xAI URL
- [x] Update preflight, readme, and skills
- [x] Update Jaribu and Playwright tests, including a non-xAI endpoint on the factory
- [x] `./bin/dev build` is 0 warnings and 0 errors
- [x] Record Results
- [x] Bring `skills/tw-blazor/SKILL.md` to 500 lines or fewer without dropping a rule: tighten
      the AI-key text this task added, or move detail into a file under `skills/tw-blazor/references/`
      and link it. Do not raise the limit.
- [x] `./bin/dev lint-skills` passes locally; record it in Results.

## Resume note (2026-12-11): Lint skill specs red on PR #795

The walk parked at merge: `Lint skill specs` failed (run 48717336939; the flake rerun failed the
same way). vally: `tw-blazor` spec-compliance, "File length (501 lines) exceeds limit (500)".
This task's edit to `skills/tw-blazor/SKILL.md` pushed it one line over.

## Review

- Round 1: Done
- Round 2: Done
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
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 157456df-f229-44e0-95f8-333e7c20c0b5, max-turns 500, Done — 2026-12-11T04:39:40Z
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 04589c3f-8bba-4174-b9f6-78c569623942, max-turns 500, Done — 2026-12-11T04:44:42Z
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session a682df2e-7532-4a55-8c86-c7be7cbcb912, max-turns 500, Done — 2026-12-11T04:46:36Z
- Review oracle: reviewed by reviewer-grok (grok, effort 3, roster general, turn cap 200), round 1, disposition clean, 0 open findings — 2026-12-11. This harness did not supply a vendor session id.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a2636c-ba1a-7bb3-ac40-211058fbd88d, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-11T04:56:24Z
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 41c95015-b096-4a59-9a16-1157ef376e28, max-turns 500, Done — 2026-12-11T05:05:52Z
- Review oracle: reviewed by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session 01a2637e-64c9-7570-9c3c-6f463c99a9a1, effort 3, roster general, turn cap 200, round 2, disposition clean, 0 open findings — 2026-12-11
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a2637e-64c9-7570-9c3c-6f463c99a9a1, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-11T05:14:55Z

## Results

Ask now resolves one OpenAI-compatible chat target (endpoint, model, API key) per turn instead of an xAI key. Options bind from one `AI` section (`AiChatOptions` / `AiChatDefaults`: `AI:ApiKey`, `AI:Endpoint` default `https://api.x.ai/v1`, `AI:Model` default `grok-4.7`). `IChatTargetResolver` returns a `ResolvedChatTarget` (endpoint, model, key, `AiByokMode`, `ChatTargetOrigin`) with the same precedence as before: a host `AI:ApiKey` always wins, then `Allow` → user then site, `Required` → user only, `Off` → site only, unreadable mode → `Required`. `IAiChatClientFactory` / `OpenAiChatClientFactory` build `OpenAIClient` for that endpoint and model, and `GetAgentChatConfiguration` reports the resolved model. Site and user targets (`ISiteChatTarget`, `IUserChatTarget`) are one protected JSON row each (`ChatTarget` payload `{"endpoint","model","apiKey"}`) named `site.chat.api-key` / `user.{id}.chat.api-key` under the `TimeWarp.Architecture.ChatApiKey` purposes. `IProtectedSecretStore.SetAsync` now takes the suffix, so the stored suffix is the key's and not the JSON's. Set validates all three fields through `ChatTargetFields` and rejects the whole write. `IChatTargetProbe` then probes `GET {endpoint}/models` with the submitted key before anything is saved, for site and user targets. Endpoints are stored without a trailing slash. Routes are `api/admin/ai/chat-target` (`chat-target.get/set/clear`) and `api/users/current/chat-target` (`user-chat-target.*`). `AiByokMode` replaces `XaiByokMode` (JSON `aiByokMode`, migration `20261211040000_RenameSiteSettingsByokMode` renames the column). Failure classification also reads `error.type` and treats `insufficient_quota` as credits exhausted, and the copy says "the API key" / "the provider". Admin → AI and Profile edit endpoint, model, and key through `ChatTargetState` / `UserChatTargetState` (`ChatEndpointInput`, `ChatModelInput`, `ChatApiKeyInput` and their `UserChat*` twins). Speech keeps `AiChatDefaults.SpeechEndpoint` (`wss://api.x.ai/v1/stt`) and borrows only the resolved key. Preflight, readme, and skills use the `AI` keys. Nothing reads the old `XAI` keys, purposes, or JSON. The smoke search below still matches `XaiByokMode` in historical migrations, their designers, and the new rename migration. That is expected: migration history is not rewritten. `dev regenerate-generated` left the goldens unchanged.

Evidence: [evidence/readme.md](evidence/readme.md): [ai-page.png](evidence/ai-page.png), [authentication-page.png](evidence/authentication-page.png), [agent-ask.png](evidence/agent-ask.png), [ask-privacy-banner.png](evidence/ask-privacy-banner.png), [ask-starter-prompts.png](evidence/ask-starter-prompts.png), [ask-turn-footer.png](evidence/ask-turn-footer.png), [profile-page.png](evidence/profile-page.png).

Gates:

- `./bin/dev build` — PASS, 0 errors, 0 warnings.
- `./bin/dev regenerate-generated` — no diff.
- `./bin/dev test <runfiles>` (one call) — PASS 9/9:
  - `source/container-apps/web/features/agent-chat/chat-target-status-tests.cs` — passed
  - `source/container-apps/web/features/agent-chat/site-chat-target-tests.cs` — passed
  - `source/container-apps/web/features/agent-chat/user-chat-target-tests.cs` — passed
  - `source/container-apps/web/features/agent-chat/complete-agent-chat/complete-agent-chat-tests.cs` — passed
  - `source/container-apps/web/features/agent-chat/get-agent-chat-configuration/get-agent-chat-configuration-tests.cs` — passed
  - `source/container-apps/web/features/agent-chat/transcribe-agent-audio/transcribe-agent-audio-tests.cs` — passed
  - `source/container-apps/web/features/settings/update-ai-byok-mode/update-ai-byok-mode-tests.cs` — passed
  - `source/container-apps/web/features/settings/update-assistant-name/update-assistant-name-tests.cs` — passed
  - `source/container-apps/web/features/settings/update-site-settings/update-site-settings-tests.cs` — passed
- `source/container-apps/web/features/agent-chat/user-chat-target-harness-tests.cs` is an include for the two user/site runfiles, not a standalone runfile (no `#if !JARIBU_MULTI`). It ran through them.
- `./bin/dev test <project test files>` (one call, then a rerun of the 4 that failed) — PASS:
  - `tests/.../agent-chat/ai-chat-telemetry-tests.cs` — passed
  - `tests/.../agent-chat/ai-chat-upstream-fake-tests.cs` — passed
  - `tests/.../agent-chat/ai-chat-upstream-key-tests.cs` — passed. It includes the new `Site_Target_Endpoint_And_Model_Reach_The_Factory` and `User_Target_Endpoint_And_Model_Reach_The_Factory`.
  - `tests/.../agent-chat/ai-chat-upstream-policy-tests.cs` — passed
  - `tests/.../agent-chat/ai-upstream-failure-tests.cs` — passed
  - `tests/.../agent-chat/chat-target-admin-tests.cs` — passed
  - `tests/.../agent-chat/chat-target-probe-tests.cs` — passed
  - `tests/.../settings/site-settings-endpoint-tests.cs` — passed
  - `tests/.../open-api-delete-request-body-tests.cs` — passed
  - `tests/.../open-api-required-request-members-tests.cs` — passed after a fix: Set now requires `apiKey`, `endpoint`, and `model`.
  - `tests/.../open-api-typed-id-tests.cs` — passed
  - `tests/.../web-spa-integration-tests/.../api-key-form-dirty-tests.cs` — passed
  - `tests/.../web-spa-integration-tests/.../clear-chat-target-confirmation-tests.cs` — passed
  - `tests/.../web-spa-integration-tests/.../ai-page-assistant-draft-tests.cs` — passed
  - `tests/.../web-spa-integration-tests/.../role-state-contract-actions-tests.cs` — passed
  - `tests/.../web-spa-integration-tests/.../action-catalog-tests.cs` — passed after a fix: `UpdateAiByokMode` now sorts first.
  - `tests/.../web-spa-integration-tests/.../agent-ask-readiness-tests.cs` — passed
  - `tests/.../web-spa-integration-tests/.../ask-privacy-banner-tests.cs` — passed
  - `tests/.../web-spa-integration-tests/.../ask-starter-prompts-tests.cs` — passed
  - `tests/.../web-spa-integration-tests/.../ask-turn-error-tests.cs` — passed
  - `tests/.../web-spa-integration-tests/.../catalog-agent-*-tests.cs` (the `CatalogAgent_` class) — passed after the same sort fix in `catalog-agent-webmcp-tests.cs`
  - `tests/.../web-spa-integration-tests/.../command-palette-tests.cs` — passed
  - `tests/.../web-spa-integration-tests/.../form-draft-state-tests.cs` — passed
  - `tests/.../web-spa-integration-tests/.../form-prefill-convention-tests.cs` — passed after the same sort fix
  - `tests/.../web-spa-integration-tests/.../profile-page-prefill-tests.cs` — passed
  - `tests/tools/dev-cli-tests/ai-preflight-tests.cs` — passed
- `./bin/dev test --project timewarp-architecture-analyzers-tests --filter-class ContractAgreementAnalyzer_` — passed. The dev CLI will not run `contract-agreement-analyzer-tests.cs` alone because one class name contains another; that naming is older than this task.
- `./bin/dev test --project architecture-conformance-tests` — passed. `architecture-package-model.cs` had text changes only.
- Playwright: `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/clear-chat-target-playwright-tests.cs tests/container-apps/web/web-spa-playwright-tests/page-context-redaction-playwright-tests.cs` — PASS 2/2 (`ClearChatTargetPlaywright_`, `PageContextRedactionPlaywright_`). The clear test now registers the shared `AcceptingChatTargetProbe`, because site saves probe first. The other touched Playwright files had string or rename changes only and run in CI nightly.
- Evidence pass: `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/authentication-page-playwright-tests.cs tests/container-apps/web/web-spa-playwright-tests/ask-panel-design-playwright-tests.cs tests/container-apps/web/web-spa-playwright-tests/ask-surface-playwright-tests.cs` — PASS 3/3:
  - `authentication-page-playwright-tests.cs` — passed
  - `ask-panel-design-playwright-tests.cs` — passed
  - `ask-surface-playwright-tests.cs` — passed
- Resume (lint fix): `skills/tw-blazor/SKILL.md` is 498 lines again (vally limit 500). The AI-key paragraph this task added was tightened from 9 lines to 7, with every rule kept.
- `./bin/dev lint-skills` — PASS, 17/17 skills linted (`tw-blazor` 2/2 checks), and `tw-web-api-contracts` eval.yaml is valid.
- Not run here, as this oracle requires: the full `./bin/dev test` (CI) and the audit (host step).

Review disposition (round 2, 2026-12-11): clean. Roster general, effort 3. Round 1 and round 2 each raised no findings. Final counts: bug 0, suggestion 0, nit 0 (open 0, fixed 0, wontfix 0). No wontfix and no escalation. After round 1, the host audit bumped TimeWarp.Ramani.UseCases, TimeWarp.Ramani.Classes, and TimeWarp.Ramani.Classes.Generators.Sources from 1.0.0-beta.29 to 1.0.0-beta.30. Paths: `review/review-framework.md`, `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.

### How to validate

**Smoke** — from the task worktree:

```bash
rg -n "XAI:|XaiApiKey|XaiByok|xai-api-key" source tools skills tests
./bin/dev build
```

**Expect**:

- The search matches only `XaiByokMode` in the migrations folder: history, designers, and the `RenameSiteSettingsByokMode` migration.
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

Playwright classes: `ClearChatTargetPlaywright_` and `PageContextRedactionPlaywright_`. CI runs Playwright nightly.

## Blocked

2026-12-11: parked at the evidence gate: source/container-apps/web/projects/web-spa/features/admin/ai/pages/AiPage.razor (evidence/ai-page.png): ## Results is missing [ai-page.png](evidence/ai-page.png), source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor (evidence/authentication-page.png): ## Results is missing [authentication-page.png](evidence/authentication-page.png), source/container-apps/web/projects/web-spa/features/application/modals/agent-ask/AgentAsk.razor (evidence/agent-ask.png): ## Results is missing [agent-ask.png](evidence/agent-ask.png), source/container-apps/web/projects/web-spa/features/application/modals/agent-ask/AskPrivacyBanner.razor (evidence/ask-privacy-banner.png): ## Results is missing [ask-privacy-banner.png](evidence/ask-privacy-banner.png), source/container-apps/web/projects/web-spa/features/application/modals/agent-ask/AskStarterPrompts.razor (evidence/ask-starter-prompts.png): ## Results is missing [ask-starter-prompts.png](evidence/ask-starter-prompts.png), source/container-apps/web/projects/web-spa/features/application/modals/agent-ask/AskTurnFooter.razor (evidence/ask-turn-footer.png): ## Results is missing [ask-turn-footer.png](evidence/ask-turn-footer.png), source/container-apps/web/projects/web-spa/features/profiles/pages/ProfilePage.razor (evidence/profile-page.png): ## Results is missing [profile-page.png](evidence/profile-page.png)

## Parked

2026-12-11 at merge: PR #795 CI is red; refusing merge. check 'Lint skill specs' (run 48717336939) concluded failure.

No failing command output.

## Learnings

- No misread. `## Goal (implementer restatement)` matches the numbered requirements. Its acceptance list is shorter than those requirements: it does not restate that Ask stays on `GetResponseAsync`, the ban on the Responses API and an Azure `api-key` header, the field bounds, the probe's 401/403 scrub and fallback sentence, host-managed read-only and a null suffix, the `data-qa` names, `SetupCommand` / `AI__ApiKey`, or the "your team" ban. It does name the EF column rename, which the numbered requirements leave implicit in the `AiByokMode` rename. The code follows the numbered requirements, including the constraints the acceptance list does not restate. Not an open finding.

