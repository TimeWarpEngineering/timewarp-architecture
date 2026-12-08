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

## Checklist

- [ ] Inspect how Aspire CLI (`aspire start --isolated`) and DCP randomize ports and what signal/env/config is passed to `AppHost`
- [ ] Audit `source/container-apps/aspire/projects/aspire-app-host/` and `tools/dev-cli/` for all `IsProxied = false`, pinned ports, and launch-profile ports (including `22124` from `./bin/dev run`)
- [ ] Evaluate whether isolated mode needs `IsProxied = false` or `Ingress:HttpPort` pinning, considering Caddy/WSL `*.timewarp.work` vs isolated worktree runs
- [ ] Document the recommended fix, validation steps, and whether a follow-up implementation task is required in `## Results`

## Session

- Created: 2119202 (2026-12-08)

## Notes

- Related active/recent work: task `581` (`kanban/in-progress/581-surface-actionable-x-ai-upstream-errors-in-ask-chat-ui`) hit this crash while validating under `aspire start --isolated`.
- Related `ganda why` history: PR #286 (`abd6b0ddb3`, `3e69a1aa71`), `bc16af0f3`, `31af31855`, task `469-003` (`15e93cb370`), task `566` (`390dbd381c`).
