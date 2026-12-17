# Round 1 — general
**Date:** 2026-12-18
**Scope reviewed:** branch `task/633-update-aspire-to-17-0-2` vs `master` (merge-base `1f8479c`). Rubric: `tw-review-standards` Evidence policy and Review rubric.

## Summary

The Aspire pin matches the task. `<AspireVersion>` is 17.0.2, `Aspire.Hosting.EntityFrameworkCore` is `$(AspireVersion)-preview.1.26615.6`, and the other Aspire package lines still read that property. The three Design-region notes in `ingress-resource.cs`, `postgres-resources.cs`, and `publish-target.cs` now say 17.0.2. The recorded ilspycmd comparison is specific enough to cover those notes. `## Goal (implementer restatement)` matches the task requirements; there is no misread.

The agent-reach change follows the existing postgres flag. `.template.config/template.json` excludes `source/container-apps/web/features/feedback/**` when `!postgres`. `PermissionIds` still defines `AdminFeedbackManage` and `FeedbackFileSelf` outside that folder, and `web-jaribu-tests.csproj` already defines `postgres` because runfile `#:property` lines are inert in the aggregator. Gating those two expected ids under `#if postgres`, and defining `postgres` on the standalone runfile the way `markdown-content-negotiation-tests.cs` does, matches that shape. The recorded matrix run covers the generated no-postgres case. The reviewer did not re-run build, test, or audit.

The same Aspire commit also bumps TimeWarp.Nuru and TimeWarp.Nuru.DevCli to 4.0.0-beta.24. That pin is outside the task, outside the packages Notes say `aspire update` proposed, and outside Results. That is the open finding.

## Issues

### Issue 1 — Severity: bug
- File: Directory.Packages.props:32
- Description: Violation. Commit `d5388b99a` changes `TimeWarp.Nuru` and `TimeWarp.Nuru.DevCli` from `4.0.0-beta.23` to `4.0.0-beta.24` (lines 32–33) in the same edit as the Aspire pin. Trigger: that commit on a tree whose merge-base still has beta.23. The task names `<AspireVersion>` and the EntityFrameworkCore preview suffix. Notes list the packages `aspire update` proposed (AppHost, Dotnet, Docker, Kubernetes, Azure.AppContainers, Yarp, PostgreSQL, Azure.PostgreSQL, EntityFrameworkCore, plus a reverted `aspire.config.json` and literal-version rewrite). Nuru is absent from that list, from `## Results`, and from the commit message. Impact: `Directory.Packages.props` is the central pin generated apps restore, so every generated app takes Nuru 4.0.0-beta.24 with no stated reason and no record of what that beta changes. The task 389 comment above the pin already accepts any 4.0.0 beta, which beta.23 satisfies. The recorded build, aspire-tests, matrix smoke, and audit ran on the final tree, so they show that beta.24 restores; they do not cover why the pin moved.
- Suggestion: Restore both `PackageVersion` lines to `4.0.0-beta.23`. If this Aspire update requires beta.24, name the dependency that forces it and record that reason in `## Results`. Recurrence: `## Results` names every `PackageVersion` line the commit changes. No new audit check; this is one unrecorded pin, and the task 389 nuru check already requires the 4.0.0 line.
- Status: open
