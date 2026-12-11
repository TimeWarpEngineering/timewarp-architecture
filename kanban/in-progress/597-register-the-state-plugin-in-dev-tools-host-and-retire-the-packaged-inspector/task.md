# Register the State plugin in dev-tools-host and retire the packaged inspector

## Description

Task 595 added the thin `dev-tools-host` (TimeWarp.DevTools.Shell) beside the packaged State inspector and left the inspector in place until `TimeWarp.DevTools.State` shipped (timewarp-dev-tools task 007). 007 is done and `TimeWarp.DevTools.State` 1.0.0-beta.4 is on nuget.org, matching the Shell and Hosting pins (1.0.0-beta.4).

Register the State plugin in `dev-tools-host`, point the web-server and web-spa State exporters at that host, then retire the packaged inspector.

Current packaged-inspector call sites (check for more):

- `source/container-apps/aspire/projects/aspire-app-host/` (`web-server-resource.cs` `AddRunModeTooling`, `ingress-resource.cs`, `constants.cs`, `global-usings.cs`, the csproj)
- `source/container-apps/web/projects/web-server/web-server-state-dev-tools.cs`
- `source/container-apps/web/projects/web-spa/program.cs`
- `tests/container-apps/web/web-spa-playwright-tests/state-dev-tools-wasm-playwright-tests.cs`
- `tests/container-apps/aspire/aspire-tests/state-dev-tools-model-tests.cs` and the publish suites

## Requirements

- Add `TimeWarp.DevTools.State` (pin 1.0.0-beta.4 in `Directory.Packages.props`) to `dev-tools-host`, register it, and map its ingest endpoints (`POST /ingest/spans`, `POST /ingest/manifest`) with the development CORS the plugin expects for the web-spa origin.
- `TIMEWARP_STATE_DEVTOOLS_ENDPOINT` (and whatever the WASM client reads) points at the `timewarp-dev-tools` resource, not `timewarp-devtools`.
- Remove `AddTimeWarpStateDevTools()` / `WithTimeWarpStateDevTools` and the `timewarp-devtools` resource. Drop `TimeWarp.State.DevTools.Hosting` and `TimeWarp.State.DevTools.App` package references and pins when nothing else uses them. Keep the Export package the emitters need.
- Run mode only; publish mode adds neither resource (publish suites keep rejecting both names).
- Template flags: the host stays in the `web` region; `--web false` still builds.

## Acceptance criteria

- [ ] `dev-tools-host` lists plugin `state` and `/state` renders the inspector.
- [ ] In run mode web-server and web-spa export to `timewarp-dev-tools`; the State DevTools model tests assert it and assert `timewarp-devtools` is gone.
- [ ] No reference to `AddTimeWarpStateDevTools`, `WithTimeWarpStateDevTools`, or the packaged inspector resource remains in `source/` or `tests/`.
- [ ] The WASM State DevTools Playwright test passes against the new host (it runs nightly in CI; run it locally and record the result).
- [ ] `./bin/dev build`, the Aspire model and publish tests, and `dev template-smoke` are green.

## Notes

- timewarp-state task 176 retires the App and Hosting packages after both successors exist; this task is the template-side successor.
- The run-graph plugin is task 422, which also registers in this host. Do not do it here.
