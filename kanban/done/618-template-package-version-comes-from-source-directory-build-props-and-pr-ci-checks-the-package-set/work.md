# Work — 618

## Goal (implementer restatement)

Master CI is red because the template package (`TimeWarp.Architecture`) sat at beta.38 while the
other 11 packages moved to beta.39. The repo stated the version twice, and pull request CI never
checked the package set, so the split reached master unseen.

Done means:

- `<Version>` is written once, in `source/Directory.Build.props`. The standalone
  `timewarp-templates` tree reads that value, so an audit `released-version` bump or a hand edit of
  that one line moves all 12 packages. The comment in both props files says so and why.
- Both trees evaluate to 2.0.0-beta.39; no further bump.
- A local pack of the 12 packages (`dev workflow --phase publish --pack` path, or `PackAsync`)
  produces all 12 at 2.0.0-beta.39 and the package-set verification passes.
- Results records why PR `ci (publish)` missed the split.
- A pull request that touches a version file, a packable project, template content, or the package
  rules runs the package-set check before merge, with the least new CI.
- A test proves the classify rule turns the check on for those paths and that a split version
  fails the package-set verification; the workflow header comment and the classify Design notes
  match.
- `dev build` and `dev check-version` pass.

## Results

The template package (`TimeWarp.Architecture`) no longer declares its own version.
`timewarp-templates/Directory.Build.props` reads the `<Version>` value from
`source/Directory.Build.props` at evaluation, so `source/Directory.Build.props` is the one version
line for all 12 packages. The `ganda repo audit` released-version fix, `dev check-version`, and a hand
bump all edit or read that line, and the template follows. Both trees now evaluate to 2.0.0-beta.39.
Pull requests now run master's package-set check before merge. Classify writes a new `pack_check`
output. It is on for every staging (master) run, and on a pull request whose diff touches a
package-set path: `Directory.Build.props`/`.targets` at the root or under `source/`, a `source/`
`*.csproj`, `timewarp-templates/`, `.template.config/`, the package rule files
(`release-packages.cs`, `architecture-packable-project-service.cs`, `workflow-template-packages.cs`),
or the CI roots. When `pack_check` is on, `ci (publish)` runs `--pack`: it packs the 12 packages and
runs the same `VerifyPackageSet` check master runs. It uploads nothing on a pull request, because
staging still keys on `packages`. The publish leg stays on for those paths, including a dev-CLI-only
package-rule change, which task 534 had narrowed to `ci (fast)`.

**Why PR `ci (publish)` missed the split.** `workflow.yml` added `--pack` to the publish leg only
when classify wrote `packages=true`. `ReleasePackages.StagesPackages` sets that only for a push or
dispatch on `refs/heads/master`. On a pull request, `ci (publish)` ran `dev workflow --phase publish`
with no `--pack`, so it never packed the template or verified the set. `pack-only` is master-only as
well (`pack = stages && !ci`). The beta.39 split (`be6b000dc` bumped only `source/`) therefore passed
PRs 614 to 617 and first failed in master's `pack-only`.

**Version read choice.** MSBuild reads the value with a regex property function over
`source/Directory.Build.props`. The templates tree does not import that file, because it pulls in
the root props (analyzers, platform switches, `RepositoryRoot` assets) and the templates tree is a
standalone build. A shared version props file would move the line away from
`source/Directory.Build.props`, which the audit fix and `dev check-version` edit and read. A target
fails the build when no value was read. A `/p:Version` global property (the template smoke's
`2.0.0-smoke`) still overrides it. The comments in both props files record this.

Platform `PackageVersion` pins in `Directory.Packages.props` stay at 2.0.0-beta.38. The task bumps
nothing ("nothing else bumps the version"), and `dev check-version` passes.

### How to validate

Gates run on this tree:

- `./bin/dev build`: PASS, 0 errors and 0 warnings (94.5s).
- `./bin/dev test --no-build tests/tools/dev-cli-tests/release-packages-tests.cs`: PASS
  (CandidateProjectPaths_Given_ 4/4, MasterPackages_Given_ 8/8, Workflow_Given_ 5/5).
- `./bin/dev test --no-build tests/tools/dev-cli-tests/workflow-path-classes-tests.cs`: PASS (7
  classes, including the new IsPackageSetPath_Given_). Both files ran in one `dev test` call: 10
  class runs passed, 0 failed. dev-cli-tests is a csproj test project, not a runfile.
- `./bin/dev check-version`: PASS. Source 2.0.0-beta.39, 1 increment ahead of nuget 2.0.0-beta.38;
  all 12 packages checked, TimeWarp.Architecture included.
- `./bin/dev workflow --phase pack` (local clean, build, and pack): PASS. "Packable set (12) at
  2.0.0-beta.39", "Package set verified: 12 packages at 2.0.0-beta.39", and
  `TimeWarp.Architecture.2.0.0-beta.39.nupkg` is among the 12 `.nupkg` files.
- `./bin/dev template-smoke` (default variant): PASS ("Template smoke SUCCEEDED").
- `ganda repo audit` was not run here. The host audit step runs it on the pushed head.
- `./bin/dev deps check` was not run: no package reference changed.

Proof that a split version fails on a pull request (test command:
`./bin/dev test tests/tools/dev-cli-tests/release-packages-tests.cs tests/tools/dev-cli-tests/workflow-path-classes-tests.cs`):

- `MasterPackages_Given_.SplitVersionPullRequest_Should_RunThePackageSetCheck`: a pull request that
  changes `source/Directory.Build.props` keeps the publish leg and writes `pack_check=true`, with
  `packages=false`.
- `Workflow_Given_.StagedPackages_Should_ComeFromPublishOrPackOnly`: the publish leg passes `--pack`
  on `pack_check`, not on `packages`. `--pack` runs `CiRunPromotion.VerifyPackageSet`, the check that
  printed master's "Missing package(s): TimeWarp.Architecture.2.0.0-beta.39.nupkg".
- `IsPackageSetPath_Given_` and `ClassifyCiLegs_Given_.PackageRuleDiff_Should_RunPublish`: version
  files, `source/` csproj files, the template tree, the package rules, and CI turn the check on.
  Unrelated paths do not.
- `CandidateProjectPaths_Given_.SourceVersionEdit_Should_MoveTheTemplateVersion`: in a temp tree, a
  source version edited to 9.8.7-beta.618 makes the template evaluate to 9.8.7-beta.618.
  `TemplateProps_Should_DeclareNoVersionOfItsOwn` fails if a literal version returns to the
  templates props. `Repository_Should_PackTheTwelvePackages` now also asserts that every packable
  project's `PackageVersion` equals the source line.

Smoke on the PR: the `ci (publish)` log shows `Pipeline: clean -> build -> publish all -> pack` and
"Package set verified: 12 packages at 2.0.0-beta.39". Expect no `staged-packages` or `Packages-*`
artifact on the PR run. After merge, expect master CI on the merge commit to go green (operator
step; the beta.39 release waits on it).

### Review

Round 1, effort 2, roster general (Grok session `01a27db8-4e25-7c33-8700-73c462269171`). The reviewer did not re-run build, test, or audit. Counts: bug 0 open / 0 fixed / 0 wontfix, suggestion 0, nit 0. Final open count 0. Disposition: **clean**. Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Spec corrections

- Original: "verify in the existing PR job if it already packs, otherwise make classify run
  `pack-only` (build and pack, no upload) for those paths." Change: the PR job did not pack. Instead
  of starting the separate `pack-only` job (its own runner, clean, and full `dev build`), classify's
  `pack_check` adds `--pack` to the existing `ci (publish)` leg, which has already built Release.
  Same check, same paths, no upload, and no new job. The goal (the package-set check runs before
  merge with the least new CI) is unchanged.
- "the template content" is read as the paths that can change the package set: `timewarp-templates/`
  (the pack project tree) and `.template.config/`. It does not mean every template-content root
  (`source/`, `tests/`, `skills/`, ...), which would pack on nearly every pull request. `source/`
  project files and `Directory.Build.props` are covered as packable-project and version files.

## Checklist additions

- The `./bin/dev build`, `dev check-version`, `ganda repo audit`, `./bin/dev template-smoke` item
  stays unticked. Build, check-version, and template-smoke passed here; `ganda repo audit` belongs to
  the host audit step on the pushed head.

## Learnings

Goal restatement checked against `task.md`. No misread. The done criteria match the requirements: one `<Version>` line, both trees at 2.0.0-beta.39 with no further bump, a local pack of the 12 packages, the reason PR `ci (publish)` missed the split, the package-set check before merge with the least new CI, and a named test. The two spec corrections stay inside that goal: `--pack` on the existing publish leg instead of a separate `pack-only` job, and "template content" read as `timewarp-templates/` plus `.template.config/` rather than every template-content root. The app-workflow agreement line did not require a file change. The touched `workflow-template-*` endpoints are excluded from generated apps, and `.github/app-workflows/workflow.yml` is unchanged.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 4534dc08-38d3-40ff-96cb-d4b464b1d0a5, max-turns 500, Done — 2026-12-16T07:15:54Z
- Review oracle: general, Grok, session 01a27db8-4e25-7c33-8700-73c462269171, effort 2, turn cap 120, clean — 2026-12-16
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a27db8-4e25-7c33-8700-73c462269171, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-16T07:31:03Z

## Review

- Round 1: Done
