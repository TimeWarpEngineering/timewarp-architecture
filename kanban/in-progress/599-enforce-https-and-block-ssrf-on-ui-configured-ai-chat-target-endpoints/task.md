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

- [x] Tighten `ChatTargetFields.IsAcceptableEndpoint` to require `https://` and update `EndpointMessage`
- [x] Implement a reusable SSRF-safe IP classifier and `SocketsHttpHandler` (`AllowAutoRedirect = false` + validated `ConnectCallback`)
- [x] Apply the SSRF-safe handler to `ChatTargetProbe` (`chat-target-probe` `HttpClient`)
- [x] Apply the SSRF-safe handler to `OpenAiChatClientFactory` for `Site` and `User` targets while keeping `Host` targets operator-trusted
- [x] Update existing tests and add unit/integration tests for `http://` rejection, loopback/private/metadata/IPv4-mapped IPv6 rejection, redirect rejection, public HTTPS acceptance, and host-origin exemption
- [x] Verify build, tests, and `ganda repo audit` (build and tests on this tree; host audit after push)

## Goal (implementer restatement)

UI-configured chat targets (site and user) must only accept `https://` endpoints, with no localhost exception. Outbound probe and chat-completion calls for those origins must refuse redirects and refuse connections to loopback, private, link-local/metadata, ULA, CGNAT, unspecified, multicast, broadcast, and IPv4-mapped IPv6 equivalents, connecting only to an IP that passed that check. Host-tier `AI:Endpoint` stays operator-trusted (http and local allowed). Rejected endpoints return a fixed message and never echo resolved IPs.

Acceptance: `IsAcceptableEndpoint` is HTTPS-only; a shared SSRF-safe `SocketsHttpHandler` (`AllowAutoRedirect = false` + connect-time IP check) is used by `ChatTargetProbe` and by `OpenAiChatClientFactory` for Site/User; Host origin is unguarded; tests cover http rejection, blocked addresses, redirects, public HTTPS, and the host exemption.

## Session

- Created: 10499 (2026-12-11)
- Implement oracle: implemented by implementer-cursor (cursor, vendor unknown, model cursor-grok-4.6-high), session 657841da-064b-4f76-b91a-4fb066d89cc7, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-11T23:51:08Z
- Review oracle round 1: claude (claude-opus-5-5), tw-implementation-review, effort 2, roster general, turn cap 120. Blocked, fix pass needed for M1 M2 M3 M4 M5 — 2026-12-12
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 5cb9f785-f56b-4879-997c-087f14102aed, max-turns 120, artifacts general.md, merged.md — 2026-12-11T23:53:58Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 463e906c-ba79-4c87-9b31-c70a47c78253, max-turns 500, Done — 2026-12-12T00:03:11Z
- Review oracle round 2: claude (claude-opus-5-5), tw-implementation-review, effort 2, roster general, turn cap 120. Done, disposition clean — 2026-12-12

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5; fixed in implement-fix-2 (2026-12-12)
- Round 2: Done
## Notes

- Follows task 454 (`kanban/done/454-replace-the-x-ai-ask-client-with-one-open-ai-compatible-target/task.md`).
- Task 601 (provider presets + `/models` discovery) depends on this task so model discovery inherits the HTTPS-only and SSRF-safe client from day one.

## Results

UI-configured chat targets (site and user) now require an absolute `https://` endpoint, with no localhost exception. The save-time probe and Site/User chat completions share one SSRF-safe named `HttpClient`: `AllowAutoRedirect` is false, and `ConnectCallback` resolves the host, skips blocked addresses (loopback, RFC 1918, CGNAT, link-local/metadata, IPv6 ULA, unspecified, multicast, broadcast, and IPv4-mapped IPv6 equivalents), and connects only to a validated IP. The classifier also blocks reserved `240.0.0.0/4` and the IPv6 forms that carry an IPv4 address (NAT64 `64:ff9b::/96` and `64:ff9b:1::/48`, 6to4 `2002::/16`, Teredo `2001::/32`, IPv4-compatible `::/96`). The handler turns off the system proxy so the check always sees the target, sets `NoDelay` on its socket, and the named client drops the Aspire standard resilience and service-discovery handlers and uses an infinite `HttpClient.Timeout`, so a slow completion is not cut off at 10 s and resent. A blocked address or a 3xx returns a fixed "not a public HTTPS address" problem and never echoes a resolved IP. Host-tier `AI:Endpoint` stays operator-trusted: `OpenAiChatClientFactory` leaves `Transport` unset for `ChatTargetOrigin.Host`, so local Ollama and http remain allowed there. Classifier and HTTPS-payload unit tests live in `web-server-integration-tests` so they do not add a co-located runfile `NoWarn` above the suppression baseline.

### How to validate

Smoke: `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/agent-chat/chat-target-outbound-address-tests.cs source/container-apps/web/features/agent-chat/chat-target-status-tests.cs source/container-apps/web/features/agent-chat/user-chat-target-tests.cs tests/container-apps/web/web-server-integration-tests/features/agent-chat/chat-target-probe-tests.cs tests/container-apps/web/web-server-integration-tests/features/agent-chat/chat-target-outbound-tests.cs tests/container-apps/web/web-server-integration-tests/features/agent-chat/ai-chat-telemetry-tests.cs tests/container-apps/web/web-server-integration-tests/features/agent-chat/chat-target-admin-tests.cs`

Also: `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/agent-chat/ai-chat-upstream-key-tests.cs`.

Expect: all pass. Validators reject `http://`. The classifier also blocks `240.0.0.0/4`, NAT64, 6to4, Teredo, and IPv4-compatible IPv6. The outbound handler has `UseProxy` false, and with `AddStandardResilienceHandler` and `AddServiceDiscovery` as client defaults the outbound client's handler chain has neither handler while a control client has both. The classifier blocks loopback/private/metadata/CGNAT/ULA/mapped IPv6 and allows public addresses. The probe refuses 3xx and blocked IPs with the fixed sentence. Host origin does not install the SSRF transport; Site and User do.

Gates:

- `./bin/dev build` — PASS, 0 errors, 0 warnings.
- `./bin/dev test <files>` (one call) — PASS 10 passed, 0 failed:
  - `source/container-apps/web/features/agent-chat/chat-target-outbound-address-tests.cs` — passed (runfile)
  - `source/container-apps/web/features/agent-chat/chat-target-status-tests.cs` — passed (runfile)
  - `source/container-apps/web/features/agent-chat/user-chat-target-tests.cs` — passed (runfile)
  - `tests/container-apps/web/web-server-integration-tests/features/agent-chat/chat-target-probe-tests.cs` — passed (not a standalone runfile; no `#if !JARIBU_MULTI`; CI runs the project)
  - `tests/container-apps/web/web-server-integration-tests/features/agent-chat/chat-target-outbound-tests.cs` — passed (not a standalone runfile; no `#if !JARIBU_MULTI`; CI runs the project)
  - `tests/container-apps/web/web-server-integration-tests/features/agent-chat/ai-chat-telemetry-tests.cs` — passed (not a standalone runfile; no `#if !JARIBU_MULTI`; CI runs the project)
  - `tests/container-apps/web/web-server-integration-tests/features/agent-chat/chat-target-admin-tests.cs` — passed (not a standalone runfile; no `#if !JARIBU_MULTI`; CI runs the project)
- `./bin/dev deps check` — not run; no package reference changed.
- `ganda repo audit` — not run here; the host audit step runs it after push.

Fix pass for review round 1 (M1–M5):

- `./bin/dev build` — PASS, 0 errors, 0 warnings.
- `./bin/dev test <files>` (one call) — 3 passed, 1 failed (`Registration_Drops_Host_Resilience_And_Service_Discovery_Handlers`: the test's service collection had no `IConfiguration` for service discovery). Test-only fix, then rerun of that file — PASS 1 passed, 0 failed.
  - `source/container-apps/web/features/agent-chat/chat-target-outbound-address-tests.cs` — passed (runfile)
  - `tests/container-apps/web/web-server-integration-tests/features/agent-chat/chat-target-outbound-tests.cs` — passed on rerun (not a standalone runfile; CI runs the project)
  - `tests/container-apps/web/web-server-integration-tests/features/agent-chat/chat-target-probe-tests.cs` — passed (covers the named client registration; not a standalone runfile)
  - `tests/container-apps/web/web-server-integration-tests/features/agent-chat/ai-chat-upstream-key-tests.cs` — passed (covers `AiChatUpstream`; not a standalone runfile)
- `./bin/dev deps check` — not run; no package reference changed.

Audit fix (analyzer-suppressions): moved the classifier tests out of a co-located runfile so they no longer add seven `#:property NoWarn` ids above the baseline.

- `./bin/dev build` — PASS, 0 errors, 0 warnings.
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/agent-chat/chat-target-outbound-address-tests.cs` — PASS 1 passed, 0 failed:
  - `tests/container-apps/web/web-server-integration-tests/features/agent-chat/chat-target-outbound-address-tests.cs` — passed (not a standalone runfile; no `#if !JARIBU_MULTI`; CI runs the project)
- `./bin/dev deps check` — not run; no package reference changed.
- `ganda repo audit` — not run here; the host audit step runs it after push.

### Review

- Round 1 (effort 2, roster: general). Open: 2 bug, 1 suggestion, 2 nit (M1–M5). No disposition yet; a fix pass is needed.
  - M1 (bug): the `chat-target-outbound` named client inherits the Aspire standard resilience handler (10 s per attempt, retried POST), so Site/User completions are now cut off and resent.
  - M2 (bug): `UseProxy` is still on, so with a proxy environment variable set, `ConnectCallback` validates the proxy and not the target.
  - M3 (suggestion): NAT64, 6to4, and IPv4-compatible IPv6 forms and `240.0.0.0/4` are not blocked.
  - M4 (nit): `NoDelay` is not set on the custom socket.
  - M5 (nit): the fallback with no resolver labels the host target as `Site`.
- Fix pass (implement-fix-2): M1–M5 fixed. M1: `ChatTargetOutbound.Register` removes the resilience and service-discovery handlers and sets `Timeout` to infinite; test against the real `AiChatRegistration` with Aspire-style defaults. M2: `UseProxy = false`, asserted. M3: prefixes blocked whole, with test inputs. M4: `NoDelay = true`. M5: the no-resolver fallback labels a host key `Host`.
- Round 2 (effort 2, roster: general, fix delta `af0766f65..HEAD`): M1–M5 checked again and fixed. No new findings.
- Final counts: bug 0 open / 2 fixed / 0 wontfix; suggestion 0 / 1 / 0; nit 0 / 2 / 0.
- Disposition: **clean** (2 rounds, 0 open, no wontfix, no escalations).
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/round-2/general.md`, `review/round-2/merged.md` (last ledger), `review/disposition.md`.
