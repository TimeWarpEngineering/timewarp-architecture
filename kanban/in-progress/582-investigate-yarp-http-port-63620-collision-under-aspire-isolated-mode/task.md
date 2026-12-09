# Investigate YARP HTTP port 63620 collision under Aspire isolated mode

## Description

Research task (no product code changes in this task unless investigation shows the fix is trivial and self-contained; otherwise file a follow-up implementation task). Investigate why `aspire start --isolated` fails to randomize the YARP `http` ingress port (`63620`) and crashes `yarp` with `SIGABRT` (`AddressInUseException`) whenever a standing `master` instance is already running, and specify a clean fix.

### Incident summary

On `Tue 2026-12-08`, during the task 581 walk (`task-581-surface-actionable-x-ai-upstream-errors-in-ask`), running `aspire start --isolated` caused `yarp` to crash twice with `SIGABRT`:

- Pass 1: PID `1516245` at `11:43:13 +07`
- Pass 2: PID `1549273` at `11:54:41 +07`

These followed an initial `aspire-app-host` `SIGABRT` on `./bin/dev run` (PID `1511815` at `11:42:36 +07`, `Failed to bind to address https://127.0.0.1:22124: address already in use`).

### Core dump evidence (PID `1549273`, `yarp`)

- Signal `6 (ABRT)`, `si_code: SI_TKILL`, systemd cgroup `ganda-mem-37998b48f8084a95ad70e97c8bae7b12.scope` (peak memory `3.4 GiB`; host had `94 GiB` available, `0 B` swap used, no OOM kill).
- Aborted inside `libcoreclr.so` on unhandled CLR exception `0xe0434352`.
- Extracted managed exception chain:
  - `IOException`: `Failed to bind to address http://127.0.0.1:63620: address already in use.`
  - Inner: `AddressInUseException` / `SocketException (98): Address already in use`.
- Process environment in core dump:
  - `DOTNET_LAUNCH_PROFILE=Yarp`
  - `ASPNETCORE_URLS=https://localhost:12025;http://localhost:63620`
  - `ASPNETCORE_HTTPS_PORT=38317`
- Notice `https` was randomized (`12025` instead of `63610`), while `http` stayed pinned at `63620`.
- Aspire log (`cli_20261208T045343860_detach-child_1a3d0e6620564d2888c043146a27bcce.log`): `ingress/ingress-htbtpqsb` entered `Running` at `04:54:40.961Z` and transitioned `Running -> Finished` at `04:54:42.737Z`.

### Code & runtime root cause (with `ganda why` provenance)

- `source/container-apps/aspire/projects/aspire-app-host/appsettings.Development.json` (lines 8-11) pins `"Ingress": { "Port": 63610, "HttpPort": 63620 }`.
  - Provenance (`ganda why`, PR #286, `abd6b0ddb3` on 2026-07-20 and `3e69a1aa71` on 2026-07-21): Development pins `https` `63610` (matching the standalone `yarp` `launchSettings` port) and `http` `63620` so external clients, E2E tests, and the task-112 `*.timewarp.work` Caddy proxy in WSL have fixed URLs instead of chasing per-run random ports.
- `source/container-apps/aspire/projects/aspire-app-host/ingress-resource.cs` (`Add` / `AddRunModeProject`, lines 189-232) reads `Ingress:Port` and `Ingress:HttpPort` in run mode, sets `endpoint.Port = ingressPins.HttpsPort` on `"https"`, and when `ingressPins.HttpPort is not null` sets `endpoint.Port = ingressPins.HttpPort.Value` (`63620`) and `endpoint.IsProxied = false` on `"http"`.
  - Provenance (`ganda why` + `git log --follow` + `ingress-resource.cs` `#region Design`):
    - `bc16af0f3` (2026-10-11, `fix(yarp): keep the client scheme when Caddy fronts the ingress`): bound the pinned `http` port in-process (`IsProxied = false`) because a DCP proxy hop in front of it can replace `X-Forwarded-Proto` with plain `http` before `UseTrustedProxyForwardedHeaders` runs, dropping Caddy's `https`.
    - `31af31855` (2026-10-12, `test(aspire): closed-box AppHosts boot with dynamic ingress ports`): made configuration pins the sole port source in run mode (overriding `launchSettings` `applicationUrl`). Closed-box test AppHosts (`ClosedBoxAppHost`) clear both (`--Ingress:Port=` `--Ingress:HttpPort=`) so `http` stays proxied (`IsProxied = true`) with `endpoint.Port = null` on a dynamic port.
    - Refactored into `ingress-resource.cs` in Task 469-003 (PR #628, `15e93cb370`, 2026-11-04) and type-stem renamed in Task 566 (`390dbd381c`, 2026-12-04).
- Standing `master` worktree `yarp` (PID `879313`, running since `07:58`) already held `127.0.0.1:63620` and `[::1]:63620`, causing the isolated instance to abort on bind.

## Requirements

Answer the following research questions with verified evidence from Aspire/DCP source/behavior and `aspire-app-host` configuration:

1. How does `aspire start --isolated` (and Aspire/DCP endpoint randomization) handle `IsProxied = false` endpoints and configuration-pinned ports (`Ingress:Port`, `Ingress:HttpPort`)? What signal, environment variable, or configuration key tells `AppHost` it is running in isolated mode?
2. Why does the `http` ingress endpoint set `IsProxied = false` (building on the `ganda why` provenance above), and does isolated mode still need `IsProxied = false` or a pinned `HttpPort`?
3. Are there any other endpoints, resources, or launch-profile ports in `aspire-app-host` (besides `Ingress:HttpPort` — e.g., `22124` or other `IsProxied = false` endpoints) that collide when running `--isolated` alongside a standing `master` instance?
4. Recommend and specify the clean fix (for example, skipping `Ingress:HttpPort` pinning and allowing dynamic allocation under `--isolated`, and/or updating `./bin/dev` or Aspire isolated launch handling), and determine whether a follow-up implementation task should be created or if the fix belongs directly in a small implementation pass.

## Goal (implementer restatement)

Find out why `aspire start --isolated` keeps the YARP ingress `http` port at 63620 (and so
crashes beside a running `master`) while it randomizes everything else, and fix it if the fix is
small; otherwise file a follow-up.

Acceptance:

- Name the signal Aspire gives the AppHost in isolated mode, and show from the Aspire 17.0.1 source
  how DCP treats a pinned, non-proxied endpoint under that signal.
- Say why the `http` endpoint is non-proxied and whether isolated runs still need that.
- List every other fixed port in the AppHost and its launch profiles and say whether it collides
  under `--isolated` (including 22124).
- Specify the fix. Because it is small and self-contained, land it here: under
  `DcpPublisher:RandomizePorts=true` the AppHost applies no ingress pins, so `http` stays proxied
  on a dynamic port. `dev run` (no randomization) keeps 63610/63620 and the in-process http bind.
- Model tests prove both cases without binding a port.

## Checklist

- [x] Inspect how Aspire CLI (`aspire start --isolated`) and DCP randomize ports and what signal/env/config is passed to `AppHost`
- [x] Audit `source/container-apps/aspire/projects/aspire-app-host/` and `tools/dev-cli/` for all `IsProxied = false`, pinned ports, and launch-profile ports (including `22124` from `./bin/dev run`)
- [x] Evaluate whether isolated mode needs `IsProxied = false` or `Ingress:HttpPort` pinning, considering Caddy/WSL `*.timewarp.work` vs isolated worktree runs
- [x] Document the recommended fix, validation steps, and whether a follow-up implementation task is required in `## Results`

## Session

- Created: 2119202 (2026-12-08)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session b747cf5b-0d48-49fd-834a-9223310491bd, max-turns 500, Done — 2026-12-08T18:02:19Z
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a256d2-277d-7d21-9bcf-0fa2c8c11143, max-turns 120, artifacts none — 2026-12-08T18:06:22Z
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a256d5-cf54-7350-8ed9-4c9aca172103, max-turns 120, artifacts none — 2026-12-08T18:08:23Z
- Installed ganda changed during this walk: was 12288 bytes 385854fa79072a6ebe56320b1089781e9bacb5545c527562b5adc6a4e3bcbf54; now 12288 bytes 27e28fe65f6bfec274a9943c19848e3f96097203bae5ac82017c27b96b79e600
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a256d5-cf54-7350-8ed9-4c9aca172103, max-turns 120, artifacts none — 2026-12-08T18:17:16Z
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a256df-ccb8-7170-94ae-d309720773af, max-turns 120, artifacts none — 2026-12-08T18:20:24Z
- Review oracle: round 1 general (grok, vendor xai, model grok-4.7, session 01a258b5-2625-7350-bce3-b520051351b0), effort 2, disposition clean — 2026-12-09
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a258b5-2625-7350-bce3-b520051351b0, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-09T02:57:10Z

## Review

- Round 1: Done

## Notes

- Related recent work: task `581` (`kanban/done/581-surface-actionable-x-ai-upstream-errors-in-ask-chat-ui`, PR #772) hit this crash while validating under `aspire start --isolated`.
- Related `ganda why` history: PR #286 (`abd6b0ddb3`, `3e69a1aa71`), `bc16af0f3`, `31af31855`, task `469-003` (`15e93cb370`), task `566` (`390dbd381c`).

## Results

Under `aspire start --isolated` (and `aspire run --isolated`), the YARP ingress no longer pins its
ports, so the isolated instance no longer crashes beside a running `dev run`. The Aspire CLI tells
the AppHost it is isolated by setting `DcpPublisher__RandomizePorts=true`. In Aspire 17.0.1, DCP
(`DcpExecutor.TryGetEffectiveFixedPublicPort`) replaces a configured port with a random one only on
a **proxied** endpoint. Since `bc16af0f3` the ingress `http` endpoint was pinned to 63620 with
`IsProxied = false`, so DCP kept 63620. The `https` endpoint (proxied) became 12025, and yarp
aborted with `AddressInUseException`. Now `IngressResource.Add` reads `DcpPublisher:RandomizePorts`
and applies neither `Ingress:*` pin when it is true. The `http` endpoint then stays proxied on a
dynamic port, which is the path the closed-box test AppHosts already use. `dev run` (plain
`aspire run`, where randomization is off) keeps https 63610 / http 63620 and the in-process http
bind that Caddy's `X-Forwarded-Proto` needs. The change was small and self-contained, so it is in
this task and no follow-up task is needed.

### Findings

1. **Isolated signal and DCP behaviour.** The 17.0.1 CLI sets `DcpPublisher__RandomizePorts=true`
   and an isolated `ASPIRE_USER_SECRETS_ID` (strings in the CLI binary: `DcpPublisher__RandomizePorts`
   and "Aspire run isolated. Isolated UserSecretsId"). The AppHost reads that variable as
   `DcpPublisher:RandomizePorts` (`ConfigureDefaultDcpOptions`). `GetEffectiveIsProxied` uses the
   explicit `IsProxied` value when one is set. `TryGetEffectiveFixedPublicPort` returns "no fixed
   port" only when `randomizePorts && endpoint.IsProxied`. A proxyless endpoint therefore keeps its
   pin under isolated mode. Aspire.Hosting.Testing also defaults the key to `true`
   (`DistributedApplicationFactory`). That is why `ClosedBoxAppHost` had to clear the pins by hand.
2. **Why `http` is proxyless.** In `bc16af0f3`, a DCP proxy hop could replace Caddy's
   `X-Forwarded-Proto: https` with `http` before `UseTrustedProxyForwardedHeaders` ran. That only
   matters for the `*.timewarp.work` chain, and Caddy targets the `dev run` instance on 63620, never
   an isolated one. Isolated mode needs neither the pin nor the proxyless bind.
3. **Other fixed ports.** I audited the AppHost and every launch profile. AppHost profile: dashboard
   17304/15217, OTLP 21130, resource service 22124. Projects: yarp 63610/63620, web-server
   63611/63621, api-server 63612/63622, grpc-server 63613/63623. Postgres, State DevTools, and the
   dashboard endpoints have no fixed port or are proxied. Under `RandomizePorts`, Aspire randomizes
   all of them: proxied endpoints are skipped by `TryGetEffectiveFixedPublicPort`, and the resource
   service port is zeroed by `DashboardServiceHost.ResolveEndpoint`. The ingress `http` endpoint was
   the only `IsProxied = false` endpoint and the only collision. The earlier `22124` abort came from
   `./bin/dev run`, which is plain `aspire run` and not isolated. Two non-isolated instances share
   every launch-profile port by design (task 140), so the fix there is to use `--isolated`, not to
   change code. `tools/dev-cli` pins no ingress or dashboard ports.
4. **Recommendation, implemented:** turn off the pins when `DcpPublisher:RandomizePorts` is true
   (`ingress-resource.cs`, Design region updated). `ClosedBoxAppHost` still clears the pins. That is
   now redundant but harmless, so I left it in place. No follow-up task.
5. **Side note:** the isolated user-secrets copy kept `Ingress:PublicUrl`, so the isolated ingress
   still lists `https://arch.timewarp.work` as a display URL. It is only a link, and it points at the
   `dev run` instance.

### Gates

- `./bin/dev build`: PASS, 0 errors, 0 warnings (355.7s)
- `./bin/dev test --no-build tests/container-apps/aspire/aspire-tests/closed-box-app-host-guard-tests.cs`: PASS, 5 passed, 0 failed (csproj test file in `aspire-tests`, not a standalone runfile; dev test ran its project filtered to `ClosedBoxAppHost_Should_`)
- `./bin/dev test --no-build tests/container-apps/aspire/aspire-tests/ingress-health-check-model-tests.cs`: PASS (other `IngressResource` coverage)
- `./bin/dev test --no-build tests/container-apps/aspire/aspire-tests/state-dev-tools-model-tests.cs`: PASS (reads the ingress origins)
- No package reference changed, so there was no `deps check`.

### How to validate

Smoke: leave a `dev run` instance running on master (it holds 63610/63620/22124). From this
worktree, run `aspire start --isolated --apphost source/container-apps/aspire/projects/aspire-app-host/aspire-app-host.csproj`,
then `aspire wait ingress --apphost …`, `curl` the ingress `http` URL that `aspire describe`
prints, and `aspire stop --apphost …`.

Expect: ingress becomes Healthy on random ports and `/` returns 200, while the master yarp still
listens on 63620. Live run on 2026-12-09: ingress Healthy in 43.9s on http 38185 / https 44957
(both DCP-proxied), `GET /` 200, master pid 861528 still on 63620.
The model tests show the same thing without binding ports: `Randomized_Ports_Should_Drop_DevRun_Pins`
(http has no port and is not proxyless) and `Default_Config_Should_Keep_DevRun_Pins` (with
`RandomizePorts=false`, 63610/63620 and a proxyless http, as before).

### Review

Round 1, effort 2, roster general. Counts: bug 0, suggestion 0, nit 0 (open 0). Disposition: clean. No wontfix and no escalation. The implementer restatement matches the original task, so there is no misread under `## Learnings`.
Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Blocked

2026-12-08: review verdict refused: Done with no roster findings. Round folder: /home/steve/worktrees/github.com/TimeWarpEngineering/timewarp-architecture/task-582-investigate-yarp-http-port-63620-collision-under/kanban/in-progress/582-investigate-yarp-http-port-63620-collision-under-aspire-isolated-mode/review/round-1. Oracle log: /home/steve/.timewarp/ganda/walks/TimeWarpEngineering/timewarp-architecture/582/20261208t174953z/oracle-review-round-1-20261208t181716978z.log.

## Parked

2026-12-08 at review: review verdict refused: Done with no roster findings. Round folder: /home/steve/worktrees/github.com/TimeWarpEngineering/timewarp-architecture/task-582-investigate-yarp-http-port-63620-collision-under/kanban/in-progress/582-investigate-yarp-http-port-63620-collision-under-aspire-isolated-mode/review/round-1. Oracle log: /home/steve/.timewarp/ganda/walks/TimeWarpEngineering/timewarp-architecture/582/20261208t174953z/oracle-review-round-1-20261208t181716978z.log.

No failing command output.
