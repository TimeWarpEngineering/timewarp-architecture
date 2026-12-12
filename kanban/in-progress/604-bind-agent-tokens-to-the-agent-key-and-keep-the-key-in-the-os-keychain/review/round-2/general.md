# Round 2 — general
**Date:** 2026-12-12
**Scope reviewed:** fix delta `b11d60798` (fix(identity): DPoP htu from the public origin, DPoP scheme, and a working CLI keychain path) plus kanban commit `a7264d502`, against round 1 `merged.md` M1–M8 and the updated `## Results` / `### How to validate` in `task.md`.

## Summary

The fix pass covers all eight round-1 findings. Both bearer handlers (web and api) now build the expected `htu` from `PublicRequestOrigin.Resolve(Request)` + `Request.Path`. `Resolve` already includes `PathBase` and refuses a malformed forwarded host (returns null → proof fails). Every generated YARP route sets `X-Forwarded` (`source/container-apps/yarp/program.cs:87`), so the api path gets the public origin too. The macOS key no longer goes on argv. The CLI compiles, uses Amuru instead of the banned `Process` API, and has a recorded end-to-end run, direct and through the ingress. The custody tests cover every branch without touching process env or the real home directory. No new defects found in the delta.

## Re-verification of round 1

| ID | Verdict | Evidence |
|----|---------|----------|
| M1 | fixed | `agent-token-authentication-scheme-server.cs:188-194` and `agent-token-authentication-handler-server.cs:149-155` use `PublicRequestOrigin`; null → `false`. Web tests `Ok_Given_Dpop_Signed_For_Forwarded_Public_Origin` (200) and `Unauthorized_Given_Dpop_Signed_For_Internal_Hop_Behind_Forwarded_Origin` (401 + DPoP challenge). Recorded ingress run on 63610 returned 200, and 401 without `DPoP`. Design region gives the reason trusting the forwarded host is safe here (proof still signed, `ath`-bound, single-use). |
| M2 | fixed | `os-agent-key-store.cs:209-217`: the command goes to `security -i` on stdin; the write is confirmed by reading it back and comparing ordinally. `name` and `ServiceName` are constants, and the base64 payload has no whitespace, so the unquoted interactive line tokenizes correctly. Linux still uses stdin (`secret-tool store`). macOS path not run (Linux host), and that is recorded. |
| M3 | fixed | `## Results` records `keygen → register → token → whoami` with Kind Agent / TrustTier Keyed / identity:read, both direct and through the ingress. The run surfaced and fixed two real defects: the CLI did not compile, and the client failed with reflection JSON disabled. `AgentIdentityWireJsonContext` lists all five wire types the client sends or reads (`agent-identity-client.cs` PostAsync callers). |
| M4 | fixed | `agent-key-custody-tests.cs`: `CustodyScratch` injects `DefaultKeyFilePath` and `ReadEnvironmentVariable`. Tests cover explicit file, store unavailable (0600 + both warnings), write failure, empty store on load, store used (no PEM), and the env opt-out. How to validate lists the same branches. |
| M5 | fixed | `IsAgentTokenScheme` accepts `Bearer` and `DPoP` in both handlers; test `Ok_Given_Dpop_Authorization_Scheme`; `auth.md:32` and the Design region record it. |
| M6 | fixed | `AgentKeyLocation.Warning` carries one of four per-path messages; `CliOutput` prints that message. No caller still uses the removed `FileFallbackWarning`. |
| M7 | fixed | `DPoPDelegatingHandler` no longer builds a default inner handler; all three callers (CLI, `BoundAgentHttp`, api sample test) pass one. `CngKey` is disposed with `using`; the `ECDsaCng` hand-off disposes on throw. `AgentHttpClient.CreateHttpClient` hands ownership to `HttpClient` and disposes on a throw before that. |
| M8 | fixed | `dpop-proof.cs:133` ordinal `htm`; test `Method_compare_is_case_sensitive`. Replay store sweeps at most once per `PruneInterval` (CAS on `NextPruneTicks`) or at capacity; tests `Expired_jti_is_pruned_after_the_prune_interval` and `Full_store_keeps_the_newest_jti`. A stale entry kept until the sweep only rejects a jti whose proof is already past `iat` max age, so lazy pruning does not change accept/reject results. |

## Issues

None.

## Observations (not findings)

- `AgentKeyCustody.Create` with `--force`, a keychain that already holds a key, and a keychain write that fails: the new key goes to the PEM file with the write-failed warning, but `Load` still prefers the old keychain item. The same flow existed before this round (round-1 code had the same `TryCreate` false → file path and store-first load). It needs three failures at once, and the warning is printed, so it is below the bar for a finding here.
- `./bin/dev template-smoke` and `./bin/dev lint-skills` were not rerun on the fix pass. The record says why: no skill changed, and the template change is C# and `auth.md` only. The PR's default-variant smoke runs in CI. That is acceptable under the recorded-gates contract.
- The forwarded-origin tests are on the web handler only. The api handler has the same lines, and every YARP route sets `X-Forwarded`, so a mirror test is not required.

No gate, build, test, or audit command was run by this reviewer.
