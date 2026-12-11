# Round 1 — general
**Date:** 2026-12-12
**Scope reviewed:** branch vs `master`: `web-server-state-dev-tools.cs`, `program.cs` comment,
`skills/tw-deploy/SKILL.md` Never-ships row, new `web-server-state-dev-tools-tests.cs`, kitchen
`## Results` / `### How to validate`, `evidence/state-manifest.png`.

## Summary

The change adds one call, `AddTimeWarpStateDevToolsManifest(typeof(Web.Spa.IAssemblyMarker).Assembly)`,
inside the existing Development + `TIMEWARP_STATE_DEVTOOLS_ENDPOINT` guard in
`WebServerStateDevTools.AddExport`. Production and an unset endpoint return early before any
registration, so published targets are unchanged. Purpose/Design, the `program.cs` composition
comment, and the `tw-deploy` Never-ships row name the new post. The new test file covers the three
guard cases (Development+endpoint → 1 publisher; Development without endpoint → 0;
Production+endpoint → 0) and asserts `StateManifest.FromAssembly(web-spa)` names at least one
state. The implementer record shows `./bin/dev build` clean and the 4 tests passing. Risk is low.

Goal restatement matches the task (same call site, same guard, same assembly marker, same tests
and evidence). No misread.

## Checks made

- Guard: `AddExport` returns before any registration when not Development or the endpoint is
  blank (`web-server-state-dev-tools.cs:24-28`); the new call is after that return
  (`:49-52`). Production stays clean.
- Assembly naming uses a type in `web-spa` as the task required.
- Test isolation: the test saves and restores the endpoint variable under a lock and builds but
  never starts the host, so the publisher never posts. Other in-process tests in
  `web-server-integration-tests` build `WebApplication` for OpenAPI and do not call `AddExport`
  (checked with `rg`), so the temporary variable does not leak into them.
- Evidence: the screenshot shows the Manifest tab with **Declared states → Web.Spa**, listing
  `ChatTargetState` and `FeedbackAdminState` with their actions, and the action log on the left
  filled with prerender (`pre`/`srv`) rows. This matches the acceptance criteria.

## Observations (not findings)

- In the screenshot, long fully-qualified parameter types in the Manifest list are clipped at the
  panel's right edge, and both Diff and Manifest buttons render as selected. Both are the DevTools
  host UI (timewarp-dev-tools / timewarp-state), not this repo.
- The `program.cs` comment line edited at line 59 is longer than its neighbours. Style only.

## Issues

None.
