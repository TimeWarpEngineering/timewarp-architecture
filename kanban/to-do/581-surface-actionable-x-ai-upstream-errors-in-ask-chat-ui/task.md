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

## Checklist

- [ ] Thread `ResolvedXaiApiKey` origin/mode/key through `XaiChatUpstream` to error mapping
- [ ] Map actionable xAI upstream errors (403 credits/spending limit, 401/403 auth, 429 rate limit, safe fallback) with BYOK vs. site-key wording and secret scrubbing
- [ ] Supply `<Footer Context="context">` on `<MessageList>` in `AgentAsk.razor` to render `context.Error` cleanly with `Retry`
- [ ] Fix dark-mode error banner contrast (`--sc-ai-color-error-bg: var(--twe-danger-tint)`) in `AgentAsk.razor.css`
- [ ] Add/update server and SPA tests for upstream error mapping, BYOK vs. site copy, UI rendering, and `Retry`
- [ ] Run `./bin/dev build` and targeted `./bin/dev test` suites

## Session

- Created: 1062889 (2026-12-08)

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
