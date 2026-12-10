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

- [ ] `dev run` (or the template's Aspire run) shows the new host on the dashboard, and its page is the About plugin.
- [ ] The packaged State inspector still starts in run mode and web-server still exports to it.
- [ ] Publish output contains neither `timewarp-devtools` nor `timewarp-dev-tools`.
- [ ] `./bin/dev build` and the AppHost model tests that cover DevTools are green.

## Checklist

- [ ] Add the host project and the shell packages
- [ ] AppHost calls `AddTimeWarpDevTools<TProject>()` in run mode only
- [ ] Publish suites cover the new resource name
- [ ] Packaged inspector call left in place

## Session

- Created: 2389794 (2026-12-10), from timewarp-dev-tools task 005.

## Notes

- Task 422 depends on this task. The run-graph plugin is added to this host, not to a second host, and it does not reference `TimeWarp.State*`.
- Successor for State inspection: when timewarp-dev-tools task 007 has published `TimeWarp.DevTools.State`, a later task registers that plugin here and only then removes `AddTimeWarpStateDevTools()`. Do not file that removal from this task. timewarp-state task 176 already says the App and Hosting packages wait for both successors.
