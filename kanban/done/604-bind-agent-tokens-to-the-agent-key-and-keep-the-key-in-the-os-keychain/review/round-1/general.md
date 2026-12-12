# Round 1 — general
**Date:** 2026-12-12
**Scope reviewed:** branch vs merge-base `2950caa3b`: `source/libraries/timewarp-identity/tokens/*` (DPoP proof, JWK, replay store, token store), both `AgentTokenAuthenticationHandler`s (web and api), token issuance handler, MCP `agent_authentication`, `tools/agent-identity-cli` (custody, OS stores, HTTP client, commands), docs (`auth.md`, `llms.txt`, both agent skills, `index.json`), and the updated and new tests. Checked against task.md `## Goal (implementer restatement)`, `## Requirements`, `## Acceptance criteria`, `## Results`, and `### How to validate`.

No commands were run besides read-only `git diff`, `git log`, `rg`, and file reads. No build, test, audit, or hook was run.

## Summary

The DPoP core is sound. Compact JWS parsing, the ES256 IEEE P1363 signature, the RFC 7638 thumbprint, the `ath` check, the iat window, and one-shot jti all look right, and the unit tests cover the cases the task names. The rollout choice (binding required on every token) is recorded in the Goal and in Design regions. MCP `agent_authentication`, the server card, and the docs match the requirements.

There are two defects. First, both bearer handlers build the expected `htu` from `Request.Scheme`/`Request.Host`. Behind the YARP ingress that is the internal hop, so on any proxied or deployed host every bound call fails the URI check and returns 401. Second, the macOS keychain store passes the private key as a command-line argument, where any local user can read it. The record also has gaps: no recorded run covers the CLI end to end with a bound token, and the default-path file fallback is not tested.

## Issues

### Issue 1 — Severity: bug
- File: source/container-apps/web/features/identity/agent-token-authentication-scheme-server.cs:180 (same code at source/container-apps/api/platform/identity-host/agent-token-authentication-handler-server.cs:148)
- Description: `TryValidateDpop` builds the expected `htu` as `{Request.Scheme}://{Request.Host}{PathBase}{Path}` and `DPoPProof.Validate` compares it ordinally with the client's `htu`. Web.Server deliberately does not call `UseForwardedHeaders`. `public-request-origin.cs` and `open-api-public-server.cs` both say that behind the YARP ingress `Request.Scheme`/`Request.Host` are the internal hop (for example `http://localhost:63621`), and that the public origin arrives on `X-Forwarded-Proto`/`X-Forwarded-Host`. A client signs the URL it called (for example `https://app.example.com/api/identity/agent/me`, or the dev ingress `https://localhost:63610/...`). The two never match, so every bound request through the ingress fails with `UriMismatch` → 401 `invalid_dpop_proof`. That covers every deployed generated app and every non-.NET agent following `auth.md`. The tests pass only because the integration host and the CLI default (`https://localhost:63611`) talk to Web.Server directly with no proxy hop.
- Suggestion: Build the expected htu from `PublicRequestOrigin.Resolve(Request)` (the repo's single forwarded-origin rule, which includes PathBase) plus `Request.Path`, and return 401 when it returns null. Apply this in both handlers. Add a test that sends `X-Forwarded-Proto`/`X-Forwarded-Host` with a proof signed for the public URL and expects 200, plus a negative case. Add a line to the Design region.
- Status: open

### Issue 2 — Severity: bug
- File: tools/agent-identity-cli/services/os-agent-key-store.cs:169
- Description: `MacOsKeychainAgentKeyStore.TryWritePem` runs `/usr/bin/security add-generic-password … -w <base64 PKCS#8 PEM>`. The private key travels as a command-line argument. While `security` runs, any local user or process can read it with `ps` or the process table, and it can land in process-accounting or EDR logs. The task's goal is to keep the private key out of the agent's readable files; this exposes it more widely than the 0600 file fallback does.
- Suggestion: Do not pass the secret on argv. Either feed it on stdin (`security add-generic-password … -w` with the value as the last, valueless `-w` reads from a prompt on stdin; confirm this works non-interactively) or call the Security framework (`SecItemAdd`) through P/Invoke. If neither works without native code, report the macOS store as unavailable and fall back to the 0600 file, and update the Design region and SKILL.md.
- Status: open

### Issue 3 — Severity: bug
- File: kanban/in-progress/604-bind-agent-tokens-to-the-agent-key-and-keep-the-key-in-the-os-keychain/task.md:28 (acceptance "agent-identity-cli performs register, token, and an authenticated call end to end with a bound token")
- Description: This criterion is checked, but `## Results` records no CLI run, and no test runs the CLI. `tests/tools/agent-identity-cli-tests` compiles only custody, file, DTO, JSON, and store services, not `agent-http-client.cs` or the commands. The bound-call coverage that exists (`agent-identity-client-round-trip-tests`, `agent-protected-endpoint-tests`) goes through `DPoPDelegatingHandler`/`DPoPProof` directly. The CLI's own wiring is unexercised: `AgentHttpClient.CreateHttpClient(server, token, key)`, `AgentKeyCustody.Load` in `whoami`, and the store sidecar path.
- Suggestion: Record a real `agent keygen → register → token → whoami` run against a local host (`dev run` or the CLI's default server) in `## Results`, with the observed 200, or add a test that drives those commands. Running it through the ingress port would also confirm the Issue 1 fix.
- Status: open

### Issue 4 — Severity: suggestion
- File: tests/tools/agent-identity-cli-tests/agent-key-custody-tests.cs:57
- Description: `### How to validate` says custody tests "write a 0600 PEM when the OS store is unavailable", but `Explicit_key_file_writes_owner_only_pem` passes an explicit `--key-file` (`UsedFileFallback` is asserted false). These branches have no test: no key file with the OS store unavailable (default path, `UsedFileFallback` true, warning), and OS store available but `TryCreate` returns false (for example `secret-tool` on PATH with no Secret Service running). Those are the fallback paths the acceptance criterion names. The Os_store test also sets the process-wide `TIMEWARP_AGENT_KEY_CUSTODY` environment variable, which could race other tests in the same process.
- Suggestion: Make `PathDefaults.DefaultKeyFilePath` injectable (or add a constructor that takes a base directory), then test both fallback branches against a temp directory: assert the 0600 mode, `UsedFileFallback == true`, and that the warning is emitted. Correct the How to validate text.
- Status: open

### Issue 5 — Severity: suggestion
- File: source/container-apps/web/features/identity/agent-token-authentication-scheme-server.cs:95
- Description: RFC 9449 §7.1 sends a DPoP-bound token with `Authorization: DPoP <token>`. This host accepts only `Authorization: Bearer` plus a `DPoP` header. Off-the-shelf DPoP clients (OAuth libraries, Duende, and others) send the `DPoP` scheme and would get 401 `Bearer`. The task asked to follow RFC 9449 "unless there is a recorded reason not to", and the task's own MCP text says Bearer. No Design region records why Bearer was kept.
- Suggestion: Accept both `Bearer` and `DPoP` schemes for an agent token (binding is enforced either way), or record the reason for Bearer-only in the handler's Design region and `auth.md`.
- Status: open

### Issue 6 — Severity: nit
- File: tools/agent-identity-cli/services/agent-key-custody.cs:47
- Description: `Load` sets `UsedFileFallback = true` when the keychain is available but holds no key (line 81), for example a pre-604 `default.pem` user. The warning then says "OS keychain is not available; writing a PEM file…", which is wrong on both counts: the keychain is available, and nothing is being written.
- Suggestion: Use a separate message for the read path ("reading the PEM file; run keygen --force to move the key into the OS keychain"), or warn only on create.
- Status: open

### Issue 7 — Severity: nit
- File: source/libraries/timewarp-identity/clients/agent-key/dpop-delegating-handler.cs:34
- Description: The constructor always sets `InnerHandler = new HttpClientHandler()`. Every caller in the diff (the CLI `CreateHttpClient` and the SKILL.md snippet) then replaces it in an object initializer, so the first handler is never disposed. Also `WindowsCngAgentKeyStore` (os-agent-key-store.cs:116 and the create path) never disposes the `CngKey` it wraps, because `ECDsaCng(CngKey)` duplicates the handle.
- Suggestion: Add a constructor overload that takes the inner handler (or leave `InnerHandler` unset and let callers set it), and dispose the `CngKey` after `new ECDsaCng(cngKey)`.
- Status: open

### Issue 8 — Severity: nit
- File: source/libraries/timewarp-identity/tokens/dpop-proof.cs:131
- Description: `htm` is compared with `OrdinalIgnoreCase`. RFC 9449 §4.3 says the method check is case-sensitive, so `get` should not match `GET`. Also `InMemoryDpopReplayStore.TryAccept` (in-memory-dpop-replay-store.cs:41) walks the whole dictionary on every authenticated request (up to 100k entries) before `TryAdd`.
- Suggestion: Use `StringComparison.Ordinal` for `htm`. Prune on a timer or on a sampled call, or sweep only when the count passes a threshold.
- Status: open

## Goal restatement vs task

The restatement matches the task. It records the rollout choice (binding required immediately) that the Requirements asked for. No misread.
