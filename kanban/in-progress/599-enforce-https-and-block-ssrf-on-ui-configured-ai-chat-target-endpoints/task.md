# Enforce HTTPS and block SSRF on UI-configured AI chat target endpoints

## Description

`ChatTargetFields.IsAcceptableEndpoint` (`source/container-apps/web/features/agent-chat/chat-target-fields-contracts.cs`) currently accepts both `http://` and `https://` URLs and performs syntax validation only. Neither `ChatTargetProbe` (`source/container-apps/web/features/agent-chat/chat-target-probe-server.cs`) nor `OpenAiChatClientFactory` (`source/container-apps/web/features/agent-chat/ai-chat-client-factory-server.cs`) checks resolved IP addresses or disables HTTP redirects.

As a result, any signed-in user with `profile.write` (when `AiByokMode != Off`) or admin with `settings.write` can supply an internal URL (such as `http://169.254.169.254/...`, `http://127.0.0.1:...`, private RFC 1918 addresses, internal Aspire/container DNS names, or an external URL that returns a `302` redirect inward) and cause the server to issue outbound `GET {endpoint}/models` and `POST` chat-completion requests inside the server's private network.

End users should remain free to connect their own self-hosted AI over public HTTPS (personal VPS, reverse proxy, Cloudflare Tunnel, Tailscale Funnel, etc.), while the server blocks non-HTTPS schemes, redirects, and private/internal network targets for all UI-configured chat targets.

## Propagation

required

## Requirements

- **HTTPS-only for UI-configured endpoints:**
  - Tighten `ChatTargetFields.IsAcceptableEndpoint` (and `ChatTargetFields.EndpointMessage`) so UI-submitted endpoints (`SetChatTarget`, `SetUserChatTarget`, and any future model-discovery endpoint) require `https://` only.
  - Do not add a `localhost` UI exception; end users visiting a web app are not expected to configure `localhost`.
  - Public, user-hosted `https://` endpoints remain allowed.
- **Outbound SSRF guard on both probe and chat-completion clients:**
  - Add a shared outbound SSRF guard for UI-configured (`ChatTargetOrigin.Site` and `ChatTargetOrigin.User`, plus `ChatTargetProbe`) HTTP requests:
    - Set `AllowAutoRedirect = false` on the `SocketsHttpHandler` so an external endpoint cannot redirect the server inward.
    - Validate resolved IP addresses at connection time (e.g., via `SocketsHttpHandler.ConnectCallback`, connecting directly to the validated IP to prevent DNS rebinding).
    - Reject loopback (`127.0.0.0/8`, `::1`), RFC 1918 private (`10.0.0.0/8`, `172.16.0.0/12`, `192.168.0.0/16`), link-local / cloud metadata (`169.254.0.0/16`, `fe80::/10`), IPv6 ULA (`fc00::/7`), CGNAT (`100.64.0.0/10`), unspecified (`0.0.0.0/8`, `::`), multicast, broadcast, and IPv4-mapped IPv6 equivalents (`::ffff:...`).
  - Wire `OpenAiChatClientFactory` (`OpenAIClientOptions.Transport`) to use the SSRF-guarded `HttpClient` for non-host targets (`Site` and `User`).
- **Operator-trusted host configuration stays unblocked:**
  - Host-tier configuration (`ChatTargetOrigin.Host`, bound from `AI:Endpoint` in `user-secrets`, `appsettings*.json`, or container environment variables) is operator-trusted and may still use `http://` or local addresses (such as local Ollama or local test fakes) without UI special-casing.
- **Safe error reporting:**
  - Return a clear, fixed validation/problem message when an endpoint is rejected for scheme or private/blocked address; never echo resolved internal IPs or internal network error details.

## Checklist

- [ ] Tighten `ChatTargetFields.IsAcceptableEndpoint` to require `https://` and update `EndpointMessage`
- [ ] Implement a reusable SSRF-safe IP classifier and `SocketsHttpHandler` (`AllowAutoRedirect = false` + validated `ConnectCallback`)
- [ ] Apply the SSRF-safe handler to `ChatTargetProbe` (`chat-target-probe` `HttpClient`)
- [ ] Apply the SSRF-safe handler to `OpenAiChatClientFactory` for `Site` and `User` targets while keeping `Host` targets operator-trusted
- [ ] Update existing tests and add unit/integration tests for `http://` rejection, loopback/private/metadata/IPv4-mapped IPv6 rejection, redirect rejection, public HTTPS acceptance, and host-origin exemption
- [ ] Verify build, tests, and `ganda repo audit`

## Session

- Created: 10499 (2026-12-11)

## Notes

- Follows task 454 (`kanban/done/454-replace-the-x-ai-ask-client-with-one-open-ai-compatible-target/task.md`).
- Task 601 (provider presets + `/models` discovery) depends on this task so model discovery inherits the HTTPS-only and SSRF-safe client from day one.
