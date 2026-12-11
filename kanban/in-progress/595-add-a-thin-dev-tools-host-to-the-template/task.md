# Add a thin DevTools host to the template

## Description

timewarp-dev-tools task 005 decided how an app composes DevTools. The shell is a library. The app owns a small host project, registers the plugins it wants, and the Aspire AppHost adds that project with `AddTimeWarpDevTools<TProject>()` in run mode only. There is no pre-packaged default host in timewarp-dev-tools.

This template still launches the packaged State inspector: `WebServerResource.AddRunModeTooling` calls `AddTimeWarpStateDevTools()` and `WithTimeWarpStateDevTools` (`TimeWarp.State.DevTools.Hosting` / `TimeWarp.State.DevTools.App`). That call stays in this task. Removing it waits until `TimeWarp.DevTools.State` (timewarp-dev-tools task 007) is published and this host registers it. timewarp-state task 176 records that same order.

Task 422 (the Taratibu run-graph plugin) registers in the host this task adds. Task 422 depends on this task.

## Requirements

- Add a small Blazor Server web project the template owns. Working path: `source/container-apps/web/projects/dev-tools-host`. Match the surrounding project names if that folder does not fit.
- The host references `TimeWarp.DevTools.Shell`, calls `AddTimeWarpDevTools` with no extra plugin (the built-in About plugin is enough), calls `AddGeneratedMediator`, and maps the shell the way `documentation/writing-a-plugin.md` in timewarp-dev-tools describes.
- The AppHost references `TimeWarp.DevTools.Hosting` and, inside the existing run-mode block, calls `AddTimeWarpDevTools<TProject>()` for that project.
- Resource name: the hosting package default is `timewarp-dev-tools`. The packaged inspector's resource is `timewarp-devtools`. Keep those two names distinct. Both dashboard links read "TimeWarp DevTools" while both resources exist. That overlap ends when the packaged inspector is retired.
- Publish mode adds neither resource. Existing publish suites that reject the inspector stay green, and they also reject the new host.
- Leave `AddTimeWarpStateDevTools()` and `WithTimeWarpStateDevTools` in place. Do not register `TimeWarp.DevTools.State` here. That plugin is not published yet (timewarp-dev-tools task 007).
- Development only. No authentication. The host binds through the endpoint Aspire allocates.

## Acceptance criteria

- [x] `dev run` (or the template's Aspire run) shows the new host on the dashboard, and its page is the About plugin.
- [x] The packaged State inspector still starts in run mode and web-server still exports to it.
- [x] Publish output contains neither `timewarp-devtools` nor `timewarp-dev-tools`.
- [x] `./bin/dev build` and the AppHost model tests that cover DevTools are green.

## Goal (implementer restatement)

Give every generated app (web flag on) its own small DevTools host: a Blazor Server project that
references `TimeWarp.DevTools.Shell`, composes the shell with only the built-in About plugin, and
runs the mediator generator. The AppHost adds that project through `TimeWarp.DevTools.Hosting` in
run mode only, as resource `timewarp-dev-tools`, beside the packaged State inspector
(`timewarp-devtools`), which stays as it is.

Acceptance, in my words:

- Run mode: the AppHost model has a `timewarp-dev-tools` project resource with an `http` endpoint and
  a "TimeWarp DevTools" dashboard link; its page is the About plugin.
- The packaged inspector `timewarp-devtools` is still added in run mode and web-server still gets
  `TIMEWARP_STATE_DEVTOOLS_ENDPOINT` pointing at it.
- Publish mode (compose, kubernetes, aca, aca-neon) has neither `timewarp-devtools` nor
  `timewarp-dev-tools`; the publish suites assert both names.
- `./bin/dev build` is clean and the AppHost DevTools model tests pass.

## Checklist

- [x] Add the host project and the shell packages
- [x] AppHost calls `AddTimeWarpDevTools<TProject>()` in run mode only
- [x] Publish suites cover the new resource name
- [x] Packaged inspector call left in place

## Resume note (2026-12-11): ci (fast) red on PR #796

The walk parked at merge: `ci (fast)` failed (run 48732167580; the flake rerun failed the same
way). `architecture-conformance-tests` `Check_Should_FindNoRefusedEdge`:
"Project 'dev-tools-host' (assembly 'dev-tools-host') has no package in the model."

- [x] Add a package for `dev-tools-host` to the Muundo model in
      `tests/architecture/architecture-conformance-tests/architecture-package-model.cs`, bound to
      that assembly, in the layer it belongs to (a host, like the other container-app hosts), with
      only the allowed dependencies it actually has. Do not exclude the project from the check.
- [x] Any edge the new package needs that the model refuses: fix the reference, or state why the
      edge is legitimate in the model's Design region.
- [x] `./bin/dev test --project architecture-conformance-tests` passes locally; record it in Results.

## Results

Adds `source/container-apps/web/projects/dev-tools-host`, the app's own TimeWarp DevTools host: a
Blazor Server project that references `TimeWarp.DevTools.Shell` 1.0.0-beta.4, calls
`AddTimeWarpDevTools()` with no extra plugin (the page is the built-in About plugin), runs the
mediator generator (`AddGeneratedMediator<ClientPipeline>()`), and maps the shell as
`writing-a-plugin.md` shows. The AppHost references `TimeWarp.DevTools.Hosting` 1.0.0-beta.4 and,
inside the existing run-mode block (`WebServerResource.AddRunModeTooling`), calls
`AddTimeWarpDevTools(DevToolsHostProjectPath)`. That adds resource `timewarp-dev-tools` beside the
packaged inspector `timewarp-devtools`, which is unchanged (`AddTimeWarpStateDevTools()` and
`WithTimeWarpStateDevTools` stay). Publish mode adds neither. The compose, kubernetes, aca and
aca-neon publish suites now also reject `timewarp-dev-tools` (and the `dev-tools-host` image name
where the output names images); the State DevTools model suite gains a run-mode fact for the host and
its publish fact rejects both names; the closed-box ingress smoke boots the host and checks its root
renders the About plugin. The host is under `web/projects`, so it is in the slnx `web` region and the
template drops it with `--web false`.

Deviation: the AppHost calls the path overload `AddTimeWarpDevTools(projectPath)`, not
`AddTimeWarpDevTools<TProject>()`. This AppHost has no `Projects.*` types since Aspire 17 (every
project is added by path from `constants.cs`, no ProjectReference), and the generic overload only
resolves `new TProject().ProjectPath` and calls the path overload, so run-mode behaviour is the same.

Not done here: registering `TimeWarp.DevTools.State` and removing the packaged inspector (waits for
timewarp-dev-tools task 007); the run-graph plugin is task 422.

### How to validate

Smoke:

- `./bin/dev run`, open the Aspire dashboard. Expect resources `timewarp-dev-tools` (project) and
  `timewarp-devtools` (executable), both linked "TimeWarp DevTools". The `timewarp-dev-tools` link
  opens the About page (one navigation entry, About, plugin table row `about`).
- `aspire publish` (any target). Expect no `timewarp-devtools` or `timewarp-dev-tools` in the output.

Gates run on this pass:

- `./bin/dev build`: PASS, 0 errors, 0 warnings (after fixing CA1515 by making `Program` internal).
- `./bin/dev test --no-build <7 files>` (aspire-tests csproj, filtered to each file's classes; these are
  project tests, not standalone runfiles): PASS 8 runs, 0 failed.
  - `tests/container-apps/aspire/aspire-tests/state-dev-tools-model-tests.cs`: passed (4/4, new `RunMode_Should_AddDevToolsHostBesideInspector`)
  - `tests/container-apps/aspire/aspire-tests/compose-publish-tests.cs`: passed
  - `tests/container-apps/aspire/aspire-tests/kubernetes-publish-tests.cs`: passed
  - `tests/container-apps/aspire/aspire-tests/aca-publish-tests.cs`: passed
  - `tests/container-apps/aspire/aspire-tests/aca-neon-publish-tests.cs`: passed
  - `tests/container-apps/aspire/aspire-tests/secondary-otlp-export-model-tests.cs`: passed
  - `tests/container-apps/aspire/aspire-tests/ingress-smoke-tests.cs`: passed (13/13, new `DevToolsHost_Should_RunAndServeAboutPage`; the run started `timewarp-dev-tools`); the runner also ran `GeneratedIngressRoutes_Given_` from that file: passed
- `./bin/dev template-smoke` (default variant): SUCCEEDED. The generated app contains
  `dev-tools-host` (namespace `SmokeDefault.Web.DevToolsHost`) and builds it.
- `./bin/dev deps check`: not run; this dev CLI has no `deps` command.

Gates run on the CI fix pass (`ci (fast)` red, run 48732167580: `Check_Should_FindNoRefusedEdge`,
"Project 'dev-tools-host' ... has no package in the model"):

- `./bin/dev build`: PASS, 0 errors, 0 warnings.
- `./bin/dev test --project architecture-conformance-tests` (project tests, not a standalone runfile):
  PASS, 1 project passed, 0 failed (`Check_Should_FindNoRefusedEdge` included).
- Evidence: [evidence/dev-tools-host-about.png](evidence/dev-tools-host-about.png) (host run standalone
  on its build output, interactive circuit connected), listed in [evidence/readme.md](evidence/readme.md).

### Review

Round 1 and round 2, effort 2, roster general. Counts (round 2, the live ledger): bug 0 open / 0 fixed / 0 wontfix, suggestion 0, nit 0. Final open count 0. Disposition: clean. No wontfix and no escalation. Round 2 re-checked the host and reviewed the `WebDevToolsHost` conformance package.

Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.

## Session

- Created: 2389794 (2026-12-10), from timewarp-dev-tools task 005.
- 2026-12-11: implement node (ganda task work). Host project, AppHost wiring, tests, gates below.
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 48b1f1d2-4a16-4b8e-8620-2019a93f0101, max-turns 500, Done — 2026-12-11T06:45:00Z
- Review oracle: grok session 01a263d9-1d54-70d2-bebc-5b4ed48ab218 (2026-12-11), effort 2, roster general, round 1, disposition clean
- 2026-12-11: CI fix pass (implementer-claude, claude-opus-5-5). Added `WebDevToolsHost` to the
  Muundo package model; conformance tests green locally.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a263d9-1d54-70d2-bebc-5b4ed48ab218, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-11T06:52:27Z
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session f8db6f7b-df90-4647-bcb0-5a10e362d89b, max-turns 500, Done — 2026-12-11T07:12:21Z
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a263f2-2976-70a0-bef2-2127b6247971, max-turns 120, round 2, artifacts review/round-2/general.md, review/round-2/merged.md, review/disposition.md — 2026-12-11T07:18:35Z
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a263f2-2976-70a0-bef2-2127b6247971, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-11T07:19:28Z

## Review

- Round 1: Done
- Round 2: Done
## Notes

- Task 422 depends on this task. The run-graph plugin is added to this host, not to a second host, and it does not reference `TimeWarp.State*`.
- Successor for State inspection: when timewarp-dev-tools task 007 has published `TimeWarp.DevTools.State`, a later task registers that plugin here and only then removes `AddTimeWarpStateDevTools()`. Do not file that removal from this task. timewarp-state task 176 already says the App and Hosting packages wait for both successors.

## Parked

2026-12-11 at merge: PR #796 CI is red; refusing merge. check 'ci (fast)' (run 48732167580) concluded failure.

No failing command output.
