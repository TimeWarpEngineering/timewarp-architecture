# Surface actionable xAI upstream errors in Ask chat UI

## Description

When xAI rejects a chat completion request (for example, `403 Forbidden` with `{"code":"permission-denied","error":"Your team <uuid> has either used all available credits or reached its monthly spending limit. To continue making API requests, please purchase more credits or raise your spending limit."}`), the Ask / Akili drawer currently displays only `"Something went wrong. Please try again."` in low-contrast pink-on-pink text in dark mode.

The real reason is dropped at two separate layers:

1. **Server (`XaiChatUpstream.CompleteAsync` / `AgentChatProblems.UpstreamFailed`)**: Logs the `ClientResultException` status and a 512-character body snippet via `LogFailure`, then discards both and returns a generic `502` `"The model request failed."`.
2. **UI (`AgentAsk.razor` / `Microsoft.AspNetCore.Components.AI.MessageList`)**: `RelayChatClient` throws `InvalidOperationException` with the problem text, which `AgentContext.Error` captures, but `AgentAsk.razor` renders `<MessageList>` without a `<Footer>` template. `MessageList.RenderDefaultFooter` ignores `AgentContext.Error` and hardcodes `"Something went wrong. Please try again."`.

In addition, raw xAI copy says `"Your team …"`, which is misleading when the request used the site or host API key rather than a user's BYOK key — `"your"` refers to the site owner, not the end user.

## Propagation

likely

## Requirements

### 1. Server: classify upstream xAI errors with key-origin-aware copy

- In `source/container-apps/web/features/agent-chat/xai-chat-upstream-server.cs`, carry the resolved key metadata (`ResolvedXaiApiKey`: `XaiApiKeyOrigin`, `XaiByokMode`, and the resolved `ApiKey` for scrubbing) alongside the `IChatClient` so `CompleteAsync` knows whether the failing turn used a BYOK key (`XaiApiKeyOrigin.User`) or a site/host key (`XaiApiKeyOrigin.Site` / `XaiApiKeyOrigin.Host`).
- Keep existing `LogFailure` / `LogClientResult` OTel logging intact so full upstream status and capped response body snippets remain in server logs and traces.
- Parse `ClientResultException` status and xAI JSON error body (`code`, `error`) and map actionable failures into a clear `SharedProblemDetails` (via `AgentChatProblems` / `XaiByokCopy`):
  - **Credits exhausted / monthly spending limit reached** (e.g., `403` with `permission-denied` + credits/spending-limit message, or `402`):
    - `XaiApiKeyOrigin.User` (BYOK): tell the user their xAI account has used its available credits or reached its monthly spending limit, and to add credits, raise their spending limit, or update their key on Profile.
    - `XaiApiKeyOrigin.Site` or `XaiApiKeyOrigin.Host` (not BYOK): do **not** say `"Your team"` and do **not** expose the site's xAI team UUID. Tell the user the site's AI service has run out of credits or reached its spending limit and to contact a site administrator; when `XaiByokMode == XaiByokMode.Allow`, also note they can set their own xAI API key on Profile.
  - **Rejected / unauthorized API key** (`401`, or non-billing `403`):
    - `XaiApiKeyOrigin.User`: their xAI API key was rejected; check or update it on Profile.
    - `XaiApiKeyOrigin.Site` / `Host`: the site's xAI API key was rejected; ask a site administrator to check it (and mention setting their own key on Profile when `XaiByokMode == XaiByokMode.Allow`).
  - **Rate limited** (`429`): clear message that the AI service is rate-limited right now and to try again shortly (distinguishing user key vs. site service if appropriate).
  - **Unexpected 5xx / transport / unparseable errors**: keep a concise safe fallback without leaking stack traces, raw HTML, internal URLs, or API keys (scrub any resolved API key before surfacing any provider text, following `XaiApiKeyProbe.Scrub`).

### 2. Client / UI: display `AgentContext.Error` in `AgentAsk.razor`

- Inspect `Microsoft.AspNetCore.Components.AI.MessageList.RenderDefaultFooter` so providing `<Footer Context="context">` in `source/container-apps/web/projects/web-spa/features/application/modals/agent-ask/AgentAsk.razor` preserves any non-error footer states (`Streaming`, `WaitingForTool`, etc.) while customizing `ConversationStatus.Error`.
- In the `ConversationStatus.Error` footer alert (`role="alert"`), render the user-facing error message from `context.Error` (falling back to `"Something went wrong. Please try again."` only when the message is empty) alongside the `Retry` button wired to `context.RetryAsync()`.
- Review `RelayChatClient.GetResponseAsync` (`source/container-apps/web/projects/web-spa/features/application/agent/relay-chat-client.cs`) so turn errors carry clean prose for the user (prefer `problem.Detail` when present rather than raw `"502 Model request failed: …"` prefixes in the alert, while keeping `ChatReadinessProbe.Describe` working for readiness diagnostics).

### 3. Dark-mode contrast on the error banner

- In `source/container-apps/web/projects/web-spa/features/application/modals/agent-ask/AgentAsk.razor.css`, map `--sc-ai-color-error-bg: var(--twe-danger-tint);` alongside `--sc-ai-color-error: var(--twe-danger);` (or apply the same `--twe-danger-tint` / `--twe-danger` tokens on the custom footer alert) so dark mode does not render light pink `#ef9a9a` text on Bootstrap's `#f8d7da` background.

### 4. Tests

- Update and expand server tests in `tests/container-apps/web/web-server-integration-tests/features/agent-chat/xai-chat-telemetry-tests.cs` (or a sibling test class):
  - `403` credits/spending limit with `XaiApiKeyOrigin.Site` and `XaiApiKeyOrigin.Host` under `XaiByokMode.Allow` and `XaiByokMode.Off` (asserting no `"Your team"` wording, no team UUID in `Detail`, admin guidance, and Profile BYOK hint only when `Allow`).
  - `403` credits/spending limit with `XaiApiKeyOrigin.User` (user-directed wording).
  - `401` rejected key (User vs. Site/Host) and `429` rate limit.
  - Unexpected `500` / non-JSON body returns safe fallback and never leaks an API key.
  - Structured OTel logging still records upstream status and body snippet.
- Add/update SPA tests in `tests/container-apps/web/web-spa-integration-tests/features/application/` verifying `RelayChatClient` and `AgentAsk` render the actionable error detail in the error banner and keep `Retry` functional.

## Goal (implementer restatement)

When xAI refuses an Ask turn, the person should read one sentence that says what happened and
what to do, instead of "Something went wrong. Please try again."

Acceptance:

- The server classifies a failed xAI completion by status and JSON body (`code`, `error`):
  credits or spending limit (402, or 403/429 that mentions credits or a spending limit), rejected
  key (401, other 403, 400 that names the API key), rate limit (429), else the generic 502.
- The copy depends on whose key the turn used. The person's own BYOK key (`XaiApiKeyOrigin.User`)
  gets "your" wording and points at Profile. The site or host key never says "Your team", never
  shows the xAI team UUID, asks for a site administrator, and adds the Profile hint only under
  `XaiByokMode.Allow`.
- No provider text, key, HTML, or URL reaches the problem detail. The OTel log still records the
  status and the capped body.
- The Ask drawer's error banner shows the problem detail (fallback "Something went wrong. Please
  try again." only when empty) with a working Retry, and keeps the typing dots while streaming.
- In dark mode the banner uses `--twe-danger` on `--twe-danger-tint`, not pink on Bootstrap pink.
- Server and SPA tests cover each case above.

## Checklist

- [x] Thread `ResolvedXaiApiKey` origin/mode/key through `XaiChatUpstream` to error mapping
- [x] Map actionable xAI upstream errors (403 credits/spending limit, 401/403 auth, 429 rate limit, safe fallback) with BYOK vs. site-key wording and secret scrubbing
- [x] Supply `<Footer Context="context">` on `<MessageList>` in `AgentAsk.razor` to render `context.Error` cleanly with `Retry`
- [x] Fix dark-mode error banner contrast (`--sc-ai-color-error-bg: var(--twe-danger-tint)`) in `AgentAsk.razor.css`
- [x] Add/update server and SPA tests for upstream error mapping, BYOK vs. site copy, UI rendering, and `Retry`
- [x] Run `./bin/dev build` and targeted `./bin/dev test` suites

## Session

- Created: 1062889 (2026-12-08)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 03a2040c-0ada-4997-b431-5be5b7ca0076, max-turns 500, Done — 2026-12-08T04:53:21Z
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 2c2c1b62-f3f0-4c7f-b64e-dd9b41b89a93, max-turns 500, Done — 2026-12-08T04:56:39Z
- Review oracle: reviewed by Antigravity reviewer (effort 2, roster: general), session d19a6a63-53ad-47bc-8237-baa0682b3027, max-turns 120, disposition clean (round 1, 0 open) — 2026-12-08T05:05:00Z
- Review oracle: review by reviewer-antigravity-neon (antigravity, vendor google, model gemini-4-neon-high), session not reported, max-turns uncapped (no --max-turns flag; bound 120), artifacts general.md, merged.md, disposition.md, warning: 1 turn below the floor of 3 — 2026-12-08T05:03:29Z

## Review

- Round 1: Done

## Notes

- Key files:
  - `source/container-apps/web/features/agent-chat/xai-chat-upstream-server.cs`
  - `source/container-apps/web/features/agent-chat/agent-chat-problems-application.cs`
  - `source/container-apps/web/features/agent-chat/xai-api-key-resolver-application.cs` (`XaiApiKeyOrigin`, `ResolvedXaiApiKey`)
  - `source/container-apps/web/features/agent-chat/xai-byok-copy-application.cs`
  - `source/container-apps/web/features/agent-chat/xai-api-key-probe-server.cs` (reference `Scrub` helper)
  - `source/container-apps/web/projects/web-spa/features/application/agent/relay-chat-client.cs`
  - `source/container-apps/web/projects/web-spa/features/application/modals/agent-ask/AgentAsk.razor`
  - `source/container-apps/web/projects/web-spa/features/application/modals/agent-ask/AgentAsk.razor.css`
- Prior context: task `536-002` added OTel GenAI spans and upstream error body logging on `XaiChatUpstream`, leaving `AgentChatProblems.UpstreamFailed()` generic.
- Check whether `xai-speech-to-text-server.cs` also calls `AgentChatProblems.UpstreamFailed()` and keep its behavior clean / compatible.

## Results

When xAI refuses an Ask turn, the drawer now says what happened and what to do instead of "Something went wrong. Please try again." `XaiChatUpstream` keeps the resolved key's origin and BYOK mode with the rented client. A `ClientResultException` goes to the new `XaiUpstreamFailure`, which reads the status and the xAI JSON body (`code`, `error`) and returns one of three problems built only from our own copy in `XaiByokCopy`. Credits or spending limit (402, or a 403/429 that mentions credits or a spending limit) is a 502 `AI credits exhausted`. A rejected key (401, any other 403, or a 400 that names the API key) is a 502 `AI key rejected`. A rate limit (429) is a 429 `AI rate limited`. With the person's own BYOK key the sentence says "your" and points at Profile. With the site or host key it says "the site's", asks for a site administrator, never says "your team" or shows the team id, and adds the Profile hint only under `XaiByokMode.Allow`. Anything else (5xx, HTML, non-JSON) stays the generic 502 "The model request failed.", and no provider text reaches the browser, so a key, URL, or team id cannot leak. The OTel status and 512-character body log is unchanged. Speech-to-text still uses the unchanged `AgentChatProblems.UpstreamFailed()`. In the SPA, `RelayChatClient` throws the problem's detail as plain prose (`ChatReadinessProbe.UserText`; it falls back to `Describe` when the detail is empty), and `AgentAsk` passes a new `AskTurnFooter` as the `MessageList` footer. That footer keeps the library's typing dots while streaming and shows `AgentContext.Error` in the `role="alert"` banner with a Retry that calls `RetryAsync`. `AgentAsk.razor.css` maps `--sc-ai-color-error-bg` to `--twe-danger-tint`, so dark mode no longer shows light pink on Bootstrap pink. Upstream errors are never sent as 401 or 403, so the browser cannot mistake a rejected xAI key for its own sign-in failing.

Evidence: [agent-ask.png](evidence/agent-ask.png) (the `AgentAsk` drawer), [ask-turn-footer.png](evidence/ask-turn-footer.png) (the `AskTurnFooter` alert, dark mode), [ask-turn-error-light.png](evidence/ask-turn-error-light.png), [ask-turn-error-dark.png](evidence/ask-turn-error-dark.png) ([evidence/readme.md](evidence/readme.md)).

### Gates

- `./bin/dev build`: PASS, 0 errors, 0 warnings
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/agent-chat/xai-chat-telemetry-tests.cs`: PASS (Instrument_Given_, Rent_Given_, CompleteAsync_Given_, DevelopmentSettings_Given_)
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/agent-chat/xai-upstream-failure-tests.cs`: PASS
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/ask-turn-error-tests.cs`: PASS
- Covering tests for the touched production types, all PASS: `xai-chat-upstream-key-tests.cs`, `xai-chat-upstream-policy-tests.cs`, `xai-chat-upstream-fake-tests.cs`, `ask-rejection-tests.cs`, `agent-ask-readiness-tests.cs`, `catalog-agent-relay-tests.cs`, `source/.../complete-agent-chat/complete-agent-chat-tests.cs` (runfile)
- `./bin/dev deps check`: not run (no package reference changed)

### How to validate

Smoke: `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/agent-chat/xai-chat-telemetry-tests.cs tests/container-apps/web/web-server-integration-tests/features/agent-chat/xai-upstream-failure-tests.cs tests/container-apps/web/web-spa-integration-tests/features/application/ask-turn-error-tests.cs`

Expect: all pass. `CompleteAsync_Given_` covers a 403 credits body with a site or host key under Allow and Off (no "team", no team id, a site administrator, and the Profile hint only under Allow), the same body with a user key ("Your xAI account…"), a 401 for user, site and host keys, a 429 for user and site keys, and a 500 HTML body that contains the key (generic detail, no key). The log still records the status and body. `AskTurnError_Should_` covers the relay throwing the detail as prose and the footer rendering that detail with Retry in Error. After `RetryAsync` the turn is resent and the banner is gone.

Manual: run the app, sign in, and set an invalid or out-of-credit xAI key as the site key (Admin → AI) or on Profile. Send a message in Ask. Expect the banner to name whose key failed, a Retry button, and readable dark-mode colors (see evidence).

### Review

- **Rounds run:** 1 (effort 2, roster: `general`)
- **Final counts:** 0 bug, 0 suggestion, 0 nit (0 open, 0 fixed, 0 wontfix)
- **Disposition:** `clean` (no exceptions or escalations)
- **Artifacts:** [review-framework.md](review/review-framework.md), [merged.md](review/round-1/merged.md), [disposition.md](review/disposition.md)

## Parked

2026-12-08 at merge: PR #772 CI is red; refusing merge. check 'template-smoke' (run 47991420870) concluded failure.

No failing command output.
