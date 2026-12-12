# Round 1 — merged findings
**Date:** 2026-12-12
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 2 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: source/container-apps/web/features/agent-chat/ai-chat-registration-server.cs:37
- Description: the `chat-target-outbound` named client inherits `AddStandardResilienceHandler` and `AddServiceDiscovery` from `ConfigureHttpClientDefaults` in `AddServiceDefaults` (`aspire-service-defaults/extensions.cs:56`). Site/User chat completions now run through that client (`OpenAiChatClientFactory.CreateClientOptions`). They get a 10 s per-attempt and 30 s total timeout, and the POST is retried on top of the OpenAI pipeline's own retries. A slow completion is cut off and resent. Before this change, Site/User used the SDK transport with no resilience handler. Host is unaffected. This is the same failure the repo already recorded in `xai-speech-to-text-server.cs` Design.
- Suggestion: remove the resilience handlers from this named client. Precedent: `entra-tenant-resolver.cs:106` and `:246` (`ConfigureAdditionalHttpMessageHandlers` plus `RemoveResilienceHandlers`). Add a test against the real registration plus `AddStandardResilienceHandler` defaults showing that no `ResilienceHandler` is in the chain. Record the rule in the `chat-target-outbound-server.cs` Design region.
- Source: general
- Disposition notes: Fixed. `ChatTargetOutbound.Register` drops ResilienceHandler and ResolvingHttpDelegatingHandler (matched by type name) and sets Timeout infinite. Test `Registration_Drops_Host_Resilience_And_Service_Discovery_Handlers` uses the real registration plus Aspire defaults and a control client. Design region updated.

### M2 — Severity: bug — Status: fixed
- File: source/container-apps/web/features/agent-chat/chat-target-outbound-server.cs:19
- Description: `CreateHandler` keeps `UseProxy = true` (the default). When `HTTP_PROXY`, `HTTPS_PROXY`, or `ALL_PROXY` is set, `ConnectCallback` validates the proxy endpoint, not the target, and the proxy then dials the target. That breaks "connect only to a validated IP": an internal proxy blocks every UI target, and a proxy that can reach internal networks gets around the guard.
- Suggestion: `UseProxy = false` in `CreateHandler`. Add it to the Design region and assert it in `Handler_Disables_Redirects`.
- Source: general
- Disposition notes: Fixed. `UseProxy = false`, in Design and asserted in `Handler_Disables_Redirects`.

### M3 — Severity: suggestion — Status: fixed
- File: source/container-apps/web/features/agent-chat/chat-target-outbound-address-application.cs:37
- Description: IPv6 forms that embed an IPv4 address, other than `::ffff:0:0/96`, are allowed: NAT64 `64:ff9b::/96` and `64:ff9b:1::/48`, 6to4 `2002::/16`, and IPv4-compatible `::/96`. Reserved IPv4 `240.0.0.0/4` is also allowed. Behind a NAT64 gateway, `64:ff9b::a9fe:a9fe` reaches the metadata IP. The task does not list these ranges, so this is hardening.
- Suggestion: block those prefixes, or classify the embedded IPv4. Add test inputs.
- Source: general
- Disposition notes: Fixed. Blocked 240.0.0.0/4, ::/96, 64:ff9b::/96, 64:ff9b:1::/48, 2001::/32 (Teredo), 2002::/16 whole; test inputs added to the classifier and connect tests.

### M4 — Severity: nit — Status: fixed
- File: source/container-apps/web/features/agent-chat/chat-target-outbound-server.cs:42
- Description: the custom connect does not set `socket.NoDelay = true`, and the default `SocketsHttpHandler` connect does.
- Suggestion: set `NoDelay = true` before connecting.
- Source: general
- Disposition notes: Fixed. Socket created with `NoDelay = true`.

### M5 — Severity: nit — Status: fixed
- File: source/container-apps/web/features/agent-chat/ai-chat-upstream-server.cs:227
- Description: the fallback with no resolver labels `ISiteChatTarget.ResolveAsync`'s result `Site`, even when that result is the host target (`site-chat-target-application.cs:21`). The label now selects the SSRF transport, so on that path a host `http://localhost` target would be blocked. Production always registers the resolver.
- Suggestion: label Host when `HostChatTarget.From(options)` is non-null, or remove the fallback.
- Source: general
- Disposition notes: Fixed. Fallback labels the target Host when `HostChatTarget.From(options)` is non-null.

## Evidence

No screenshots under `evidence/` were listed for this review. No screenshots were viewed. This change has no UI surface beyond the fixed validation sentence.

## Recorded gates

`## Results` records `./bin/dev build` PASS (0 warnings, 0 errors) and one `./bin/dev test` call over the seven touched test files, PASS (10 passed). The audit is deferred to the host node. That covers this diff. The reviewer ran no build, test, audit, or targeted command.

## Goal restatement check

`## Goal (implementer restatement)` matches the task Requirements (HTTPS-only UI endpoints with no localhost exception, no redirects, connect-time IP checks over the listed ranges, Host exempt, fixed message). No misread.

## Duplicates / conflicts

- None. Single reviewer.
