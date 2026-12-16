# Work

## Goal (implementer restatement)

A generated app that keeps YARP and turns API and gRPC off fails to build. `ConfigureRoutes` in the Aspire AppHost takes `AppHostProjects` and reads it only inside the API and gRPC flag regions. With both flags off the parameter is unused, and RCS1163 fails the build. No suppression is allowed.

Done means:

- That flag combination builds with `dev build` and no new suppression.
- The other AppHost files do not have the same unused-parameter failure for each single flag turned off.
- Template smoke generates and builds this combination, so the next flag-only use fails in the template CI instead of in an instance.

## Review

- Round 1: Done

## Notes

- Single-flag-off still uses the parameter: API off keeps the gRPC catch-all, gRPC off keeps the API catch-all, web off keeps both, YARP off excludes `ingress-resource.cs`, Postgres does not touch this method.
- `Add`, `AddRunModeProject`, `AddPublishedImage`, and `AcaNeonCompute.ApplyTo` still read `AppHostProjects` when web is on, which this combination is.
- YARP on with API, gRPC, and web all off is not a matrix shape and is not what an instance generates. That shape can still leave project parameters unused. It stays out of this change.

## Results

A generated app that keeps YARP and turns API and gRPC off now builds. `ConfigureRoutes` takes `AppHostProjects` only when API or gRPC is on, because the web routes target the named HTTP cluster and do not read that project. With both flags off the parameter was unused and RCS1163 failed the build. No suppression was added. Single-flag-off combinations still use the parameter: API off keeps the gRPC catch-all, gRPC off keeps the API catch-all, web off keeps both, YARP off excludes the ingress file, and Postgres does not touch the method. `Add`, `AddRunModeProject`, `AddPublishedImage`, and `AcaNeonCompute.ApplyTo` still read the projects when web is on. `SmokeNoApiNoGrpc` (`--api false --grpc false`, YARP and web left on) is on the template-smoke matrix, so nightly CI builds this shape.

### How to validate

Smoke: `dotnet run --file tools/dev-cli/dev.cs -- template-smoke --variant SmokeNoApiNoGrpc`

Expect: `Template smoke SUCCEEDED`. The generated solution build reports 0 warnings and 0 errors. The generated `ConfigureRoutes` takes only the YARP configuration builder.

- `./bin/dev build` — PASS 0 Error(s), 0 Warning(s) in 146.2s. Log: `artifacts/dev-logs/build.log`.
- No test file was added or edited. `tests/container-apps/aspire/aspire-tests/ingress-smoke-tests.cs` and `tests/container-apps/aspire/aspire-tests/ingress-health-check-model-tests.cs` cover the all-flags-on ingress. They are not standalone runfiles (no `#if !JARIBU_MULTI` guard). CI runs them.
- `dotnet run --file tools/dev-cli/dev.cs -- template-smoke --variant SmokeNoApiNoGrpc` — SUCCEEDED. Generated solution build 0 Warning(s), 0 Error(s) in 23.89s. `create-role-tests.cs` 6/6 passed standalone. `hello-tests.cs` 4/4 passed standalone. `web-jaribu-tests` 641/641 succeeded via MTP. `api-jaribu-tests` and `timewarp-testing-tests` correctly excluded (`--api false`). Generated `dev build` passed.
- `./bin/dev lint-skills` — 17 skill(s) linted, 17 passed. The first run failed because vally was not installed. Installed `@microsoft/vally-cli@0.19.0` and reran.
- No package reference changed, so `./bin/dev deps check` was not run.

### Review

- Rounds: 1. Roster: general (effort 1).
- Final counts: bug 0, suggestion 0, nit 0. All statuses are 0 open, 0 fixed, 0 wontfix.
- Disposition: **clean**.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.
- The goal restatement matches `task.md`, so no misread is recorded. The reviewer ran no gates; the review read the diff and the record above.

## Checklist additions

None.

## Refactor proposal

YARP on with API, gRPC, and web all off can still leave `AppHostProjects` unused on `Add`, `AddRunModeProject`, `AddPublishedImage`, and `AcaNeonCompute.ApplyTo`, and can leave the YARP configuration builder unused on an empty `ConfigureRoutes`. No instance generates that shape. It is not in the matrix.

## Spec corrections

None.

## Session

- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a27fb6-18a1-7352-8246-da77208cb1ed, max-turns 500, Done — 2026-12-16T16:57:53Z
- Review oracle: reviewer (claude, model claude-opus-5-5), effort 1, roster general, turn cap 80, round 1, disposition clean, Done — 2026-12-17
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 08d3fba5-fcec-4953-94c4-0d25573e6b19, max-turns 80, artifacts general.md, merged.md, disposition.md — 2026-12-16T17:01:33Z

## Parked

2026-12-16 at ci: No CI checks ran on PR #828 into fix/crunchit-regen (waited 10m; saw no workflow run for head a25935f); a workflow on fix/crunchit-regen triggers pull_request, but no check registered; checked .github/workflows/workflow.yml on fix/crunchit-regen: its pull_request trigger has no paths filter, so a filter is not the cause; GitHub starts no pull_request run while a pull request conflicts with its base, and a later push to fix/crunchit-regen starts none; once the head merges cleanly with fix/crunchit-regen, a push to the head starts a run. Refusing merge. Exception only: --allow-no-ci merges unverified.

No failing command output.
