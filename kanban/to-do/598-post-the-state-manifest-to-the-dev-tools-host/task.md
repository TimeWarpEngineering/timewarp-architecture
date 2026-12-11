# Post the State manifest to the DevTools host

## Description

The State inspector in this app's DevTools host (task 597) has a Manifest tab. It lists the states each assembly declares and their actions. In the running template it reads "No manifest yet. Call AddTimeWarpStateDevToolsManifest in the inspected app." Steven saw that on 2026-12-11.

The message is correct. `WebServerStateDevTools.AddExport` in `source/container-apps/web/projects/web-server/web-server-state-dev-tools.cs` registers the span exporter and nothing else. No project calls `AddTimeWarpStateDevToolsManifest`, so nothing posts to `POST /ingest/manifest`.

Register the manifest publisher in web-server, next to the exporter.

Facts checked on 2026-12-11:

- Every state in this repository is declared in the `web-spa` assembly. No other project has one.
- `web-server` has a project reference to `web-spa`, so it can pass that assembly.
- `TimeWarp.State.DevTools.Export` is pinned at `12.0.0-beta.23` and has `AddTimeWarpStateDevToolsManifest(this IServiceCollection, params Assembly[])`. It reads `TIMEWARP_STATE_DEVTOOLS_ENDPOINT` and registers nothing when that variable is not set.
- The publisher is a hosted service. It posts once when the host starts and does not retry. The AppHost already makes web-server wait for the DevTools host (`web-server-resource.cs`), so the DevTools host is up when the post happens.
- `TimeWarp.State.DevTools.Wasm` has no manifest support. The server is the only place that can post it.

## Requirements

- In `WebServerStateDevTools.AddExport`, behind the guard that is already there (Development, and `TIMEWARP_STATE_DEVTOOLS_ENDPOINT` set), call `AddTimeWarpStateDevToolsManifest` with the `web-spa` assembly. Name the assembly through a type in `web-spa`, the way `program.cs` names other assemblies.
- Confirm the `web-spa` assembly carries `StateManifestAttribute`. The State source generator emits it when the referenced `TimeWarp.State` defines the attribute. If it is missing, find why and fix that here.
- Production and every published target register nothing, as today.
- Update the Purpose and Design regions of `web-server-state-dev-tools.cs`, and any document that lists what web-server sends to DevTools.
- Add a test beside the existing coverage for this file: with the endpoint variable set in Development the publisher is registered, and with it unset, or outside Development, it is not. A test that reads the `web-spa` assembly asserts `StateManifest.FromAssembly` returns a manifest that names at least one state.

## Acceptance criteria

- [ ] With the template running under Aspire, the State inspector's Manifest tab lists the `web-spa` states and their actions. Save a screenshot as evidence.
- [ ] Action, State and Diff tabs still fill as before.
- [ ] No manifest publisher is registered in Production or without the endpoint variable.
- [ ] `./bin/dev build` and the tests named above are green.

## Checklist

- [ ] Register the manifest publisher beside the exporter
- [ ] Confirm the `web-spa` manifest attribute
- [ ] Tests
- [ ] Region comments and documents
- [ ] Manifest tab screenshot

## Session

- Created: b65fc23f-b8b9-40a1-9c9e-f246f9e62cb6 (2026-12-11), from a timewarp-dev-tools session.

## Notes

- Origin: Steven 2026-12-11, with a screenshot of the empty Manifest tab from the Aspire-launched template.
- A DevTools host that restarts loses the manifest until web-server restarts, because the post happens once and the host holds it in memory. That is a timewarp-state limit, not this task.
