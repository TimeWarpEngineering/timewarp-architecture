# Round 1 — merged findings
**Date:** 2026-12-18
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: open
- File: Directory.Packages.props:32
- Description: Violation. Commit `d5388b99a` changes `TimeWarp.Nuru` and `TimeWarp.Nuru.DevCli` from `4.0.0-beta.23` to `4.0.0-beta.24` (lines 32–33) in the same edit as the Aspire pin. Trigger: that commit on a tree whose merge-base still has beta.23. The task names `<AspireVersion>` and the EntityFrameworkCore preview suffix. Notes list the packages `aspire update` proposed (AppHost, Dotnet, Docker, Kubernetes, Azure.AppContainers, Yarp, PostgreSQL, Azure.PostgreSQL, EntityFrameworkCore, plus a reverted `aspire.config.json` and literal-version rewrite). Nuru is absent from that list, from `## Results`, and from the commit message. Impact: `Directory.Packages.props` is the central pin generated apps restore, so every generated app takes Nuru 4.0.0-beta.24 with no stated reason and no record of what that beta changes. The task 389 comment above the pin already accepts any 4.0.0 beta, which beta.23 satisfies. The recorded build, aspire-tests, matrix smoke, and audit ran on the final tree, so they show that beta.24 restores; they do not cover why the pin moved.
- Suggestion: Restore both `PackageVersion` lines to `4.0.0-beta.23`. If this Aspire update requires beta.24, name the dependency that forces it and record that reason in `## Results`. Recurrence: `## Results` names every `PackageVersion` line the commit changes. No new audit check; this is one unrecorded pin, and the task 389 nuru check already requires the 4.0.0 line.
- Source: general
- Disposition notes: fix pass 1 restored beta.23 and the `ganda repo audit --fix` gate (`package-pin-currency`) bumped both pins to beta.24 again. Audit fixes are the repo baseline, so beta.24 stays; the reason is recorded in `work.md` `## Results`, as the suggestion asks.

## Duplicates / conflicts

- One reviewer. Nothing to collapse.

## Evidence

The launch prompt listed no screenshots under `evidence/`. The kitchen has no image files. No screenshot was opened. This review judged the diff, the task, `work.md`, and the call sites named in the finding (template exclusion, `PermissionIds`, `web-jaribu-tests.csproj`).
