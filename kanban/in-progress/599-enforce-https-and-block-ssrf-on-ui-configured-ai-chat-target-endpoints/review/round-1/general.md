# Round 1 — general
**Date:** 2026-12-12
**Scope reviewed:** same as framework (`git diff master...HEAD`, HEAD af0766f65)

## Summary

The change meets most of the task. UI endpoints are https-only. A classifier and a `ConnectCallback` handler refuse private, loopback, metadata, CGNAT, ULA, and mapped addresses, and connect to the validated IP. The probe and the Site/User OpenAI transport share that named client, and Host leaves `Transport` unset. Rejections use one fixed sentence. The goal restatement matches the task, so there is no misread.

There are two problems. First, moving Site/User completions onto an `IHttpClientFactory` named client means they now inherit the Aspire standard resilience handler (10 s per attempt, retries that resend the POST). Second, the handler leaves `UseProxy` on, so with a proxy environment variable set the connect-time check sees the proxy address and never the target. Smaller items: IPv6 forms that embed an IPv4 address, `NoDelay`, and an origin label in the no-resolver fallback.

The recorded `## Results` cover the build (0/0) and the seven targeted test files. The audit is deferred to the host node. That record is enough for this diff. No command was run by this reviewer.

## Issues

### Issue 1 — Severity: bug
- File: source/container-apps/web/features/agent-chat/ai-chat-registration-server.cs:37
- Description: `AddServiceDefaults` (web-server `program.cs:178`) runs `ConfigureHttpClientDefaults(http => { http.AddStandardResilienceHandler(); http.AddServiceDiscovery(); })` (`aspire-service-defaults/extensions.cs:56`), and that applies to every named client, including `chat-target-outbound`. Before this change, Site/User completions used the OpenAI SDK's own transport, which has no resilience handler. Now `OpenAiChatClientFactory.CreateClientOptions` hands the OpenAI client an `HttpClient` from that named client. Site/User chat completions therefore get the standard handler's 10 s attempt timeout and 30 s total timeout, and it retries the POST, on top of the OpenAI pipeline's own retry policy. Any Site/User completion that takes longer than 10 s (common for an agent turn with tools or a slow self-hosted model) is cut off and resent. Host completions are not affected, so the regression shows up only on BYOK and site targets. The repo already ran into this exact failure: `xai-speech-to-text-server.cs` Design ("inherited the Aspire standard resilience handler (10 s per attempt, retries), which cut real clips at 10 s and resent the POST").
- Suggestion: remove the resilience handler from this named client. The precedent is `entra-tenant-resolver.cs:106` (`.ConfigureAdditionalHttpMessageHandlers(static (handlers, _) => RemoveResilienceHandlers(handlers))`), or the `RemoveAllResilienceHandlers()` builder extension if the package exposes it here. Then decide whether the probe should keep its own budget only, which it already has. Add a test that builds the client from the real `AiChatRegistration.ConfigureServices` after `ConfigureHttpClientDefaults(AddStandardResilienceHandler)` and asserts no `ResilienceHandler` is in the chain, or that a request slower than 10 s is not cut off. Record the Design rule (no resilience handler on this client, and why) in `chat-target-outbound-server.cs`.
- Status: open

### Issue 2 — Severity: bug
- File: source/container-apps/web/features/agent-chat/chat-target-outbound-server.cs:19
- Description: `CreateHandler` leaves `SocketsHttpHandler.UseProxy` at its default, `true`, so the handler picks up `HTTP_PROXY`, `HTTPS_PROXY`, and `ALL_PROXY` from the environment. When a proxy is set, `ConnectCallback` receives the proxy's `DnsEndPoint`, not the target's. The IP check then validates the proxy, and the proxy makes the real connection to the user's host, internal addresses included. That breaks the task's requirement that the server connect directly to the validated IP. If the proxy is internal (the usual corporate case), every Site/User call fails with "not a public HTTPS address". If the proxy can reach internal networks, the guard is bypassed.
- Suggestion: set `UseProxy = false` (and/or `Proxy = null`) in `CreateHandler`, state it in the Design region, and assert it in `Handler_Disables_Redirects`.
- Status: open

### Issue 3 — Severity: suggestion
- File: source/container-apps/web/features/agent-chat/chat-target-outbound-address-application.cs:37
- Description: IPv4-mapped IPv6 (`::ffff:0:0/96`) is unwrapped, but other IPv6 forms that carry an IPv4 address are not: NAT64 `64:ff9b::/96` (and `64:ff9b:1::/48`), 6to4 `2002::/16`, and the deprecated IPv4-compatible `::/96` (for example `::a9fe:a9fe`). On a host with a NAT64 gateway (some IPv6-only clusters), `64:ff9b::a9fe:a9fe` reaches 169.254.169.254. Reserved IPv4 `240.0.0.0/4` and benchmark `198.18.0.0/15` are also allowed. The task list does not name these ranges, so this is hardening and not a contract miss.
- Suggestion: block `64:ff9b::/96`, `64:ff9b:1::/48`, `2002::/16`, and `::/96` (besides `::` and `::1`, which are already covered), or extract the embedded IPv4 and classify it. Add `240.0.0.0/4`. Add test inputs.
- Status: open

### Issue 4 — Severity: nit
- File: source/container-apps/web/features/agent-chat/chat-target-outbound-server.cs:42
- Description: the default `SocketsHttpHandler` connect sets `socket.NoDelay = true`. The custom `ConnectAsync` does not, so Site/User traffic gets Nagle's delay on small writes, which the Host path does not.
- Suggestion: set `NoDelay = true` on the new socket before `ConnectAsync`.
- Status: open

### Issue 5 — Severity: nit
- File: source/container-apps/web/features/agent-chat/ai-chat-upstream-server.cs:227
- Description: when `IChatTargetResolver` is not registered, `ResolveTargetAsync` falls back to `ISiteChatTarget.ResolveAsync`. That method returns the host target when `AI:ApiKey` is set (`site-chat-target-application.cs:21`), and the fallback labels the result `ChatTargetOrigin.Site`. The label was harmless before. After this change it decides the transport, so in that fallback an operator's `http://localhost` Ollama would be blocked by the SSRF guard. `AiChatRegistration` always `TryAdd`s the resolver, so production does not hit this path today.
- Suggestion: in the fallback, label Host when `HostChatTarget.From(options)` is non-null, or drop the fallback and require the resolver.
- Status: open
