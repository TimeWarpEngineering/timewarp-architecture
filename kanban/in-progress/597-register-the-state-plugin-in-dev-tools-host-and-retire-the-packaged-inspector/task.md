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

## Goal (implementer restatement)

The app's own DevTools host (`dev-tools-host`, Aspire resource `timewarp-dev-tools`) becomes the one
State inspector. It registers the published `TimeWarp.DevTools.State` plugin (pin 1.0.0-beta.4), so
`/state` shows the inspector and `POST /ingest/spans` / `POST /ingest/manifest` accept spans, with
the plugin's Development CORS fed the web-server origins (`TIMEWARP_STATE_DEVTOOLS_CORS_ORIGINS`)
and, with yarp on, the ingress origins (`TimeWarp__State__DevTools__CorsOrigins`). In run mode the
AppHost points web-server's `TIMEWARP_STATE_DEVTOOLS_ENDPOINT` at the host's http endpoint and makes
web-server wait for it; the WASM client keeps discovering that origin from web-server's
`/_timewarp/state-devtools`. The packaged inspector (`AddTimeWarpStateDevTools`,
`WithTimeWarpStateDevTools`, resource `timewarp-devtools`, packages `TimeWarp.State.DevTools.Hosting`
and the App it brings) goes away. Publish mode adds no DevTools resource or variable.

Done when: the build is clean; the State DevTools model tests assert web-server points at and waits
for `timewarp-dev-tools`, the CORS variables land on that host, and `timewarp-devtools` is absent;
the ingress smoke fact for the old inspector is replaced by one that loads `/state` on the host; the
WASM Playwright fact posts to the real State plugin's ingest route and passes locally; no
`AddTimeWarpStateDevTools` / `WithTimeWarpStateDevTools` / `timewarp-devtools` reference is left in
`source/` or `tests/` (publish suites keep asserting the name is absent); `--web false` still builds.

## Requirements

- Add `TimeWarp.DevTools.State` (pin 1.0.0-beta.4 in `Directory.Packages.props`) to `dev-tools-host`, register it, and map its ingest endpoints (`POST /ingest/spans`, `POST /ingest/manifest`) with the development CORS the plugin expects for the web-spa origin.
- `TIMEWARP_STATE_DEVTOOLS_ENDPOINT` (and whatever the WASM client reads) points at the `timewarp-dev-tools` resource, not `timewarp-devtools`.
- Remove `AddTimeWarpStateDevTools()` / `WithTimeWarpStateDevTools` and the `timewarp-devtools` resource. Drop `TimeWarp.State.DevTools.Hosting` and `TimeWarp.State.DevTools.App` package references and pins when nothing else uses them. Keep the Export package the emitters need.
- Run mode only; publish mode adds neither resource (publish suites keep rejecting both names).
- Template flags: the host stays in the `web` region; `--web false` still builds.

## Acceptance criteria

- [x] `dev-tools-host` lists plugin `state` and `/state` renders the inspector.
- [x] In run mode web-server and web-spa export to `timewarp-dev-tools`; the State DevTools model tests assert it and assert `timewarp-devtools` is gone.
- [x] No reference to `AddTimeWarpStateDevTools`, `WithTimeWarpStateDevTools`, or the packaged inspector resource remains in `source/` or `tests/`.
- [x] The WASM State DevTools Playwright test passes against the new host (it runs nightly in CI; run it locally and record the result).
- [x] `./bin/dev build`, the Aspire model and publish tests, and `dev template-smoke` are green.

## Review

- Round 1: Done

## Notes

- timewarp-state task 176 retires the App and Hosting packages after both successors exist; this task is the template-side successor.
- The run-graph plugin is task 422, which also registers in this host. Do not do it here.

## Results

The app's DevTools host (`dev-tools-host`, Aspire resource `timewarp-dev-tools`) is now the State
inspector: it registers `TimeWarp.DevTools.State` 1.0.0-beta.4 (`AddState()`), so the shell lists
plugin `state` and `/state` renders the inspector, and the plugin maps `POST /ingest/spans` and
`POST /ingest/manifest`. In run mode the AppHost sets web-server's `TIMEWARP_STATE_DEVTOOLS_ENDPOINT`
to the host's http endpoint and makes web-server wait for it; the WASM client keeps discovering that
origin from web-server's `/_timewarp/state-devtools`. The host gets web-server's https and http
origins in `TIMEWARP_STATE_DEVTOOLS_CORS_ORIGINS` and, with yarp on, the ingress origins in
`TimeWarp__State__DevTools__CorsOrigins`, which the plugin's Development CORS unions. The packaged
inspector is retired: no `AddTimeWarpStateDevTools` / `WithTimeWarpStateDevTools`, no
`timewarp-devtools` resource, and the `TimeWarp.State.DevTools.Hosting` reference, using and pin are
gone (the App package only came in through it). `TimeWarp.State.DevTools.Export` and `.Wasm` stay.
Publish mode adds no DevTools resource or variable. Tests: the State DevTools model tests now assert
web-server points at and waits for `timewarp-dev-tools`, the two CORS variables on the host, and that
`timewarp-devtools` is absent; the ingress smoke fact for the old inspector is replaced by one that
reads `/_devtools/plugins` and `/state` on the host; the WASM Playwright fact now hosts the real
`StatePlugin` (its own `ConfigureServices` / `MapEndpoints` and CORS) instead of a stand-in and reads
its `InspectorLog`. `skills/tw-deploy` names the new resource. Evidence:
[evidence/dev-tools-host-state.png](evidence/dev-tools-host-state.png) ([evidence/readme.md](evidence/readme.md)).

Gates (run once on this tree):

- `./bin/dev build` — PASS, 0 errors, 0 warnings (first run failed on IDE0005 for an unused
  `Microsoft.AspNetCore.Http` global using in web-spa-playwright-tests; removed, rerun green).
- `./bin/dev test --no-build <files>` — PASS, 9 classes passed, 0 failed:
  - `tests/container-apps/aspire/aspire-tests/state-dev-tools-model-tests.cs` — passed
  - `tests/container-apps/aspire/aspire-tests/secondary-otlp-export-model-tests.cs` — passed
  - `tests/container-apps/aspire/aspire-tests/ingress-smoke-tests.cs` — passed (IngressSmoke and GeneratedIngressRoutes classes)
  - `tests/container-apps/aspire/aspire-tests/compose-publish-tests.cs` — passed
  - `tests/container-apps/aspire/aspire-tests/kubernetes-publish-tests.cs` — passed
  - `tests/container-apps/aspire/aspire-tests/aca-publish-tests.cs` — passed
  - `tests/container-apps/aspire/aspire-tests/aca-neon-publish-tests.cs` — passed
  - `tests/container-apps/web/web-spa-playwright-tests/state-dev-tools-wasm-playwright-tests.cs` — passed (Release branch)
- WASM Playwright fact in Debug (the branch that posts spans; `dev test` builds Release):
  `dotnet run --project tests/container-apps/web/web-spa-playwright-tests/web-spa-playwright-tests.csproj -c Debug -- --filter-class StateDevToolsWasm_Given_InspectorEndpoint`
  — PASS 1/1; the real State plugin logged `init UnsavedChangesState render=interactive` with runtime wasm.
- `./bin/dev template-smoke` — SUCCEEDED (SmokeDefault).
- `./bin/dev template-smoke --variant SmokeNoWeb` — SUCCEEDED (`--web false` builds).
- `./bin/dev template-smoke --variant SmokeNoYarp` — SUCCEEDED.
- `./bin/dev deps check` — not run: no such dev CLI verb.
- Standalone host probe: `GET /_devtools/plugins` lists `state` and `about`; `GET /state` contains
  `data-qa="state-inspector"`; an `OPTIONS /ingest/spans` preflight from a listed origin returns 204
  with `Access-Control-Allow-Origin`.

### How to validate

Smoke: `dev run`, open the dashboard's **TimeWarp DevTools** link (resource `timewarp-dev-tools`),
then click around the web app (ingress or web-server URL).
Expect: the host's nav shows State and About; `/state` shows actions from web-server (prerender,
InteractiveServer) and, in a Debug build, from the browser (runtime wasm); no `timewarp-devtools`
resource exists in the dashboard.

Smoke: `./bin/dev test tests/container-apps/aspire/aspire-tests/state-dev-tools-model-tests.cs tests/container-apps/aspire/aspire-tests/ingress-smoke-tests.cs`.
Expect: both classes pass.

Smoke: `dotnet run --project tests/container-apps/web/web-spa-playwright-tests/web-spa-playwright-tests.csproj -c Debug -- --filter-class StateDevToolsWasm_Given_InspectorEndpoint`.
Expect: 1 passed and a `[597] wasm entry in the State plugin` line.

### Review

Round 1, effort 2, roster general (Grok). Counts: bug 0, suggestion 0, nit 0, all statuses 0. Disposition: clean. No wontfix and no escalation. The restatement matches the original task, so `## Learnings` has no misread. Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 4d99e949-9f03-4397-8702-4a7611e695c6, max-turns 500, Done — 2026-12-11T10:58:08Z
- Review oracle: Grok, body tw-implementation-review, effort 2, roster general, turn cap 120, session 01a264c0-df6c-7b53-ade3-a2b486f3edbc, disposition clean — 2026-12-11
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a264c0-df6c-7b53-ade3-a2b486f3edbc, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-11T11:05:10Z
