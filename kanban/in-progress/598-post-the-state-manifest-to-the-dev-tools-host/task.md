# Post the State manifest to the DevTools host

## Description

The State inspector in this app's DevTools host (task 597) has a Manifest tab. It lists the states each assembly declares and their actions. In the running template it reads "No manifest yet. Call AddTimeWarpStateDevToolsManifest in the inspected app." Steven saw that on 2026-12-11.

The message is correct. `WebServerStateDevTools.AddExport` in `source/container-apps/web/projects/web-server/web-server-state-dev-tools.cs` registers the span exporter and nothing else. No project calls `AddTimeWarpStateDevToolsManifest`, so nothing posts to `POST /ingest/manifest`.

Register the manifest publisher in web-server, next to the exporter.

## Goal (implementer restatement)

The State inspector Manifest tab stays empty because web-server never posts a State
manifest. `WebServerStateDevTools.AddExport` already registers the span exporter in
Development when `TIMEWARP_STATE_DEVTOOLS_ENDPOINT` is set. Call
`AddTimeWarpStateDevToolsManifest` in that same guard, passing the `web-spa` assembly
named through `typeof(TimeWarp.Architecture.Web.Spa.IAssemblyMarker).Assembly`. Confirm
that assembly carries `StateManifestAttribute` so `StateManifest.FromAssembly` returns a
manifest with at least one state. Production and every published target still register
nothing. Update Purpose/Design and the docs that list what web-server sends to DevTools.
Tests: publisher registered only in Development with the endpoint set; `web-spa` yields a
non-empty manifest. With Aspire running, the Manifest tab lists those states and actions.

Done when: `./bin/dev build` is clean; the registration and `FromAssembly` tests pass; a
screenshot of the Manifest tab is saved as kitchen evidence.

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

- [x] With the template running under Aspire, the State inspector's Manifest tab lists the `web-spa` states and their actions. Save a screenshot as evidence.
- [x] Action, State and Diff tabs still fill as before.
- [x] No manifest publisher is registered in Production or without the endpoint variable.
- [x] `./bin/dev build` and the tests named above are green.

## Checklist

- [x] Register the manifest publisher beside the exporter
- [x] Confirm the `web-spa` manifest attribute
- [x] Tests
- [x] Region comments and documents
- [x] Manifest tab screenshot

## Results

`WebServerStateDevTools.AddExport` now posts the `web-spa` State manifest to the DevTools host
beside the span exporter, still only in Development when `TIMEWARP_STATE_DEVTOOLS_ENDPOINT` is
set. The publisher is `AddTimeWarpStateDevToolsManifest` with
`typeof(TimeWarp.Architecture.Web.Spa.IAssemblyMarker).Assembly`. The `web-spa` assembly already
carries `StateManifestAttribute` (source generator); `StateManifest.FromAssembly` names the
declared states. Production and an unset endpoint register nothing. Purpose/Design,
`program.cs`, and the `tw-deploy` Never-ships row name the manifest post. Evidence:
[evidence/state-manifest.png](evidence/state-manifest.png)
([evidence/readme.md](evidence/readme.md)).

Gates (run once on this tree):

- `./bin/dev build` — PASS, 0 errors, 0 warnings.
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/web-server-state-dev-tools-tests.cs` — PASS, 4 tests, 0 failed (`WebServerStateDevTools_.AddExport_Given_`). The file is not a standalone Jaribu runfile (no `#if !JARIBU_MULTI` guard); CI runs it with `web-server-integration-tests`.
- `./bin/dev deps check` — not run: no package reference change, and the dev CLI has no `deps check` verb.

### How to validate

Smoke: `dev run`, open the dashboard **TimeWarp DevTools** link, go to `/state`, click Manifest.
Expect: Declared states lists `Web.Spa` with states such as `ChatTargetState`, `CounterState`,
and their actions. Action log still fills from prerender/live stores; State shows a snapshot
tree; Diff shows a change after selecting an action.

Smoke: `./bin/dev test tests/container-apps/web/web-server-integration-tests/web-server-state-dev-tools-tests.cs`.
Expect: Development with the endpoint registers one `DevToolsManifestPublisher`; Development
without it, and Production with it, register none; `StateManifest.FromAssembly` on `web-spa`
returns a manifest with at least one state.

### Review disposition

- Rounds: 1. Roster: general. Effort: 2 (by-diff budget, 287 lines).
- Final counts: bug 0, suggestion 0, nit 0 (0 open, 0 fixed, 0 wontfix).
- Disposition: **clean**. No wontfix, no escalation.
- Paths: [review/review-framework.md](review/review-framework.md),
  [review/round-1/merged.md](review/round-1/merged.md),
  [review/disposition.md](review/disposition.md).
- Reviewer ran no build, test, or audit; it read the diff, the record above, and
  `evidence/state-manifest.png`.

## Session

- Created: b65fc23f-b8b9-40a1-9c9e-f246f9e62cb6 (2026-12-11), from a timewarp-dev-tools session.
- Implement oracle: implemented by implementer-cursor (cursor, vendor unknown, model cursor-grok-4.6-high), session ccbe2c0f-ac78-4bdd-997c-2229c19f99b9, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-11T23:47:36Z
- Review oracle: Claude Code (claude-opus-5-5), headless ganda task work, effort 2, roster general, turn cap 120; round 1 clean, 0 findings — 2026-12-12
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 000494a4-88dd-4790-995d-7bd79cd9c8ce, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-11T23:48:59Z

## Review

- Round 1: Done

## Notes

- Origin: Steven 2026-12-11, with a screenshot of the empty Manifest tab from the Aspire-launched template.
- A DevTools host that restarts loses the manifest until web-server restarts, because the post happens once and the host holds it in memory. That is a timewarp-state limit, not this task.
