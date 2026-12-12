# Round 2 — merged findings
**Date:** 2026-12-12
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 2 | 0 |

## Issues

Prior IDs from round 1, checked again against the fix delta `af0766f65..HEAD`:

### M1 — Severity: bug — Status: fixed
- File: source/container-apps/web/features/agent-chat/chat-target-outbound-server.cs:26
- Verified: `Register` removes `ResilienceHandler` and `ResolvingHttpDelegatingHandler` and sets the timeout to infinite. `AiChatRegistration` calls it. The test `Registration_Drops_Host_Resilience_And_Service_Discovery_Handlers` uses Aspire-style client defaults with a control client. The probe budget (`CancelAfter(Budget)`) and the pipeline `NetworkTimeout` are still the deadlines.

### M2 — Severity: bug — Status: fixed
- File: source/container-apps/web/features/agent-chat/chat-target-outbound-server.cs:39
- Verified: `UseProxy = false`. The Design region says why, and `Handler_Disables_Redirects` asserts it.

### M3 — Severity: suggestion — Status: fixed
- File: source/container-apps/web/features/agent-chat/chat-target-outbound-address-application.cs:40
- Verified: `240.0.0.0/4`, `::/96`, `64:ff9b::/96`, `64:ff9b:1::/48`, `2001::/32`, and `2002::/16` are blocked, with blocked and public test inputs. The public provider addresses stay allowed.

### M4 — Severity: nit — Status: fixed
- File: source/container-apps/web/features/agent-chat/chat-target-outbound-server.cs:58
- Verified: the socket is created with `NoDelay = true`.

### M5 — Severity: nit — Status: fixed
- File: source/container-apps/web/features/agent-chat/ai-chat-upstream-server.cs:224
- Verified: when there is no resolver, a host key resolves as `ChatTargetOrigin.Host`, so the SSRF transport is not applied to the operator-trusted endpoint.

No new findings on the fix delta.

## Evidence

The prompt listed no screenshots under `evidence/`, and none were viewed. The fix delta has no UI surface.

## Recorded gates

The fix pass in `## Results` records `./bin/dev build` PASS (0 warnings, 0 errors). It records `./bin/dev test` over `chat-target-outbound-address-tests.cs`, `chat-target-outbound-tests.cs`, `chat-target-probe-tests.cs`, and `ai-chat-upstream-key-tests.cs`. The first run had 1 failure from a fixture missing `IConfiguration`. The fix was test-only, and the rerun passed. The host audit node runs the audit. This record covers the delta. The reviewer ran no build, test, audit, hook, or targeted command.

## Goal restatement check

The fix pass did not change `## Goal (implementer restatement)`. It still matches the task Requirements. No misread.

## Duplicates / conflicts

- None. Single reviewer.
