# Round 1 — general
**Date:** 2026-12-11
**Scope reviewed:** branch `task/597-register-the-state-plugin-in-dev-tools-host-and` vs `master`, checked against `## Goal (implementer restatement)` and the original task.

## Summary

`dev-tools-host` registers `TimeWarp.DevTools.State` 1.0.0-beta.4 with `AddTimeWarpDevTools(devToolsBuilder => devToolsBuilder.AddState())`, the call the package readme shows. In run mode the AppHost sets web-server's `TIMEWARP_STATE_DEVTOOLS_ENDPOINT` to the `timewarp-dev-tools` http endpoint (`TimeWarpDevToolsHosting.UiEndpointName`, value `http`), waits for that resource, and puts web-server's https and http origins on `TIMEWARP_STATE_DEVTOOLS_CORS_ORIGINS`. With yarp on, the ingress block still adds the ingress origins through `TimeWarp__State__DevTools__CorsOrigins`. Publish mode adds neither resource nor those variables. `TimeWarp.State.DevTools.Hosting` (reference, using, and pin) is gone. `TimeWarp.State.DevTools.Export` and `.Wasm` stay, and the server and WASM emitters still post through them. `source/` and `tests/` have no `AddTimeWarpStateDevTools(` or `WithTimeWarpStateDevTools(` call. The name `timewarp-devtools` remains only as an absence assertion, which the goal allows.

The restatement matches the original task. The requirement's "web-spa origin" is the origin the browser uses when it loads the SPA, which in this template is web-server or, with yarp on, the ingress. That is what `PointAtDevToolsHost` and the ingress block list. No misread.

The recorded `## Results` cover the change: `./bin/dev build` 0/0, the State DevTools model tests, ingress smoke, the four publish suites, secondary OTLP, the Release Playwright class, a separate Debug run of `StateDevToolsWasm_Given_InspectorEndpoint` (1/1), `template-smoke` including `SmokeNoWeb` and `SmokeNoYarp`, and a standalone host probe of `/_devtools/plugins`, `/state`, and an ingest preflight. `### How to validate` names the smoke steps and the two re-run commands.

One targeted check, not a gate: `ilspycmd` on `TimeWarp.DevTools.State` 1.0.0-beta.4 `DevToolsIngestCors`, `TimeWarp.State.DevTools.Export` `TimeWarpStateDevToolsExport`, and `TimeWarp.DevTools.Hosting` `TimeWarpDevToolsHosting`. Reason: the AppHost stores the two CORS variable names and the endpoint variable as literals, and the model tests assert those literals, so a wrong string would still go green. The decompile shows `OriginsEnvironmentVariable` is `TIMEWARP_STATE_DEVTOOLS_CORS_ORIGINS` (read with `GetEnvironmentVariable` and split on comma or semicolon), `OriginsConfigurationKey` is `TimeWarp:State:DevTools:CorsOrigins` (the env form the ingress block sets), `EndpointEnvironmentVariable` is `TIMEWARP_STATE_DEVTOOLS_ENDPOINT`, and `UiEndpointName` is `http`. `ReadOrigins` unions the environment list and the configuration list. The Playwright fact sets the configuration key and calls `StatePlugin.ConfigureServices` / `MapEndpoints`; that is the real plugin ingest path the task asked for, and the ingress smoke fact loads `/state` on the shell. The assertions still require a wasm entry, a non-blank action name, and render `interactive`.

## Issues

<!-- none -->
