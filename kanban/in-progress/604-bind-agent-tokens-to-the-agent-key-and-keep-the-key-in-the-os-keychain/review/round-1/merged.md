# Round 1 — merged findings
**Date:** 2026-12-12
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 3 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 3 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: source/container-apps/web/features/identity/agent-token-authentication-scheme-server.cs:180; source/container-apps/api/platform/identity-host/agent-token-authentication-handler-server.cs:148
- Description: The expected DPoP `htu` is built from `Request.Scheme`/`Request.Host`, which behind the YARP ingress are the internal hop (Web.Server does not run `UseForwardedHeaders`; see `public-request-origin.cs` Design). A client signs the public URL, so every bound call through the ingress fails `UriMismatch` → 401. Every deployed app is affected. Tests and the CLI default (`https://localhost:63611`, direct) do not go through the proxy, so they miss it.
- Suggestion: Use `PublicRequestOrigin.Resolve(Request)` + `Request.Path` in both handlers (null → 401). Add a test with `X-Forwarded-Proto`/`X-Forwarded-Host` and a proof signed for the public URL (expect 200), plus a negative case. Record this in the Design region.
- Source: general
- Disposition notes: Fixed. Both handlers build the expected htu from `PublicRequestOrigin.Resolve(Request)` + `Request.Path`; a null origin fails the proof. Tests: `Ok_Given_Dpop_Signed_For_Forwarded_Public_Origin` (200) and `Unauthorized_Given_Dpop_Signed_For_Internal_Hop_Behind_Forwarded_Origin` (401). Design regions updated. CLI whoami through the ingress (63610) returned 200.

### M2 — Severity: bug — Status: fixed
- File: tools/agent-identity-cli/services/os-agent-key-store.cs:169
- Description: The macOS store passes the base64 PKCS#8 private key as an argv value (`security add-generic-password … -w <payload>`). Any local process can read it from the process table while `security` runs.
- Suggestion: Send the secret on stdin, or use `SecItemAdd` through P/Invoke. Otherwise treat the macOS store as unavailable (0600 file fallback) and update the Design region and SKILL.md.
- Source: general
- Disposition notes: Fixed. macOS sends `add-generic-password … -w <base64>` to `security -i` on stdin and confirms the write by reading the item back; Linux already used stdin. Process calls moved to TimeWarp.Amuru. Design region updated. Not run on macOS (Linux host).

### M3 — Severity: bug — Status: fixed
- File: kanban/in-progress/604-…/task.md:28 (acceptance "agent-identity-cli performs register, token, and an authenticated call end to end with a bound token")
- Description: The criterion is checked, but no CLI run is recorded in `## Results`, and no test drives the CLI's `AgentHttpClient.CreateHttpClient(server, token, key)` / `AgentKeyCustody.Load` / `whoami` path. The CLI test project does not compile the HTTP client or the commands. This is missing required coverage for an acceptance criterion.
- Suggestion: Record a real `keygen → register → token → whoami` run with the observed 200 (ideally through the ingress port too, which also proves M1), or add a test that drives those commands.
- Source: general
- Disposition notes: Fixed. A real `keygen → register → token → whoami` run is recorded in `## Results`, direct and through the ingress (200, Kind Agent). The run exposed that the CLI did not compile and that `AgentIdentityClient` needed a source-generated JSON context. Both are fixed.

### M4 — Severity: suggestion — Status: fixed
- File: tests/tools/agent-identity-cli-tests/agent-key-custody-tests.cs:57
- Description: The 0600 test uses an explicit `--key-file` (`UsedFileFallback` false). Neither real fallback branch is tested: default path with the OS store unavailable, and OS store available but `TryCreate` false. `### How to validate` misdescribes the test. The env-var test mutates process-wide state.
- Suggestion: Make the default key path injectable, test both fallback branches in a temp directory (0600 mode, `UsedFileFallback` true, warning), and correct How to validate.
- Source: general
- Disposition notes: Fixed. `PathDefaults.DefaultKeyFilePath` and `AgentKeyCustody.ReadEnvironmentVariable` are init-settable. The tests cover the default path with the store unavailable, a store write failure, an empty store on load, the env opt-out, and the explicit key file, in temp dirs (0600 asserted). No process env mutation. How to validate was corrected.

### M5 — Severity: suggestion — Status: fixed
- File: source/container-apps/web/features/identity/agent-token-authentication-scheme-server.cs:95
- Description: RFC 9449 §7.1 uses the `Authorization: DPoP` scheme for bound tokens. Only `Bearer` + `DPoP` header is accepted, and no reason is recorded (the task asked for a recorded reason when deviating). Standard DPoP clients would get 401.
- Suggestion: Accept the `DPoP` scheme as well, or record why Bearer-only in the Design region and `auth.md`.
- Source: general
- Disposition notes: Fixed. `Authorization: DPoP <token>` is accepted beside Bearer (`DPoPProof.AuthorizationScheme`). Test `Ok_Given_Dpop_Authorization_Scheme`. Recorded in the Design region and `auth.md`.

### M6 — Severity: nit — Status: fixed
- File: tools/agent-identity-cli/services/agent-key-custody.cs:47 (used from :81)
- Description: On load, when the keychain is available but empty and the PEM file is used, the warning says "OS keychain is not available; writing a PEM file", which is false on both counts.
- Suggestion: Use a separate read-path message, or warn only on create.
- Source: general
- Disposition notes: Fixed. `AgentKeyLocation.Warning` carries a per-path message: create when the store is unavailable, create when the store write failed, load when the store is unavailable, and load when the store is empty.

### M7 — Severity: nit — Status: fixed
- File: source/libraries/timewarp-identity/clients/agent-key/dpop-delegating-handler.cs:34; tools/agent-identity-cli/services/os-agent-key-store.cs:116
- Description: The constructor's default `HttpClientHandler` leaks when callers replace `InnerHandler`. The Windows store's `CngKey` is never disposed after `new ECDsaCng(cngKey)` duplicates it.
- Suggestion: Add an inner-handler overload (or no default inner handler), and dispose the `CngKey`.
- Source: general
- Disposition notes: Fixed. `DPoPDelegatingHandler` no longer builds a default inner handler; a new overload takes one. Callers were updated. Windows `CngKey` is disposed, and the `ECDsaCng` hand-off is exception-safe.

### M8 — Severity: nit — Status: fixed
- File: source/libraries/timewarp-identity/tokens/dpop-proof.cs:131; source/libraries/timewarp-identity/tokens/in-memory-dpop-replay-store.cs:41
- Description: `htm` is compared case-insensitively, but RFC 9449 §4.3 requires a case-sensitive match. The replay store does an O(n) full prune on every authenticated request.
- Suggestion: Use an ordinal `htm` compare. Prune on a threshold or sample instead of on every call.
- Source: general
- Disposition notes: Fixed. `htm` compare is ordinal (test `Method_compare_is_case_sensitive`). The replay store sweeps at most once per `PruneInterval` (30s) or at capacity. Tests are under `Replay_Store`.

## Duplicates / conflicts

- Single reviewer. M1 covers both handlers (web and api), which share the same code. M7 and M8 each group two small related nits.

## Evidence

No screenshots were listed under `evidence/` for this review, so none were viewed. The change has no page UI.
