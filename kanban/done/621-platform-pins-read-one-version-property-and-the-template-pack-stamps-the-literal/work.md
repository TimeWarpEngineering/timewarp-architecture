# Work — 621 platform pins read one version property

## Goal (implementer restatement)

Make `<Version>` in `source/Directory.Build.props` the only line a release bump edits.

- The 11 platform pins in root `Directory.Packages.props` read one property,
  `$(TimeWarpPlatformVersion)`. In this repo that property comes from the `<Version>` line, through the
  same read task 618 uses for the template package (shared, not copied).
- A generated app never reads its own `<Version>` for those pins. Packing the `TimeWarp.Architecture`
  template writes the literal version into each of the 11 pins of the shipped
  `Directory.Packages.props`. The file that does it records the mechanism and why.
- 619's pin check stays as the backstop in two modes: this repo (every pin reads the property; a
  hand-written literal fails) and a generated app (every pin is the literal release version, no pin or
  property reads the app's version). The failure text names the pack step, not "bump 11 pins".

Acceptance:

- A test edits `<Version>` in a temp tree and evaluates the pins with MSBuild: all 11 follow.
- `dev template-smoke`: the generated app has literal pins at the source version, its own `<Version>`
  bump does not move them, and the smoke's rewrite to `2.0.0-smoke` still works.
- Pack produces the 12 packages at the current version; the package-set check passes.
- `ci (fast)` pin check passes on this repo and fails on a literal pin (unit test).
- `AGENTS.md` and `releasing.md` say the version is set in one place.
- Version stays 2.0.0-beta.40.

## Results

The package version is now set in one place: `<Version>` in `source/Directory.Build.props`. The new
`msbuild/timewarp-source-version.props` reads that line into `TimeWarpSourceVersion`. Two files use it:
`timewarp-templates/Directory.Build.props` (the template package version, task 618's read moved there) and root
`Directory.Packages.props`, whose 11 platform pins now read `$(TimeWarpPlatformVersion)`. That property and its
import sit in a `templateRepository` region, so generation strips them. The template pack
(`TimeWarpStampPlatformPins` in `timewarp-architecture-template.csproj`) writes a copy of
`Directory.Packages.props` under `obj/` with each `Version="$(TimeWarpPlatformVersion)"` replaced by the literal
source version, and packs that copy in place of the committed file. A generated app therefore gets literal
pins that do not follow its own `<Version>`. The csproj comment records why this is a pack-time rewrite and not
a `template.json` symbol: a symbol value would be a second literal to bump. `PlatformPinRules` now checks two
shapes. `ReportRepository` covers this repo: `ci (fast)` and the release pipeline fail on a literal pin or a
literal property definition. `Report` covers a generated app: template-smoke and template-publish-smoke fail
unless every pin is the literal and no version-read property is left. Both failure texts name the pack step.
Template-smoke also bumps the generated app's `<Version>` to `9.9.9-app.621` and evaluates its `PackageVersion`
items with MSBuild before and after the bump. It fails if any platform pin moves, then puts the line back.
`msbuild/timewarp-source-version.props` joins the package-set paths, so a change to it runs the PR pack check.
`AGENTS.md`, `releasing.md`, and the comment on the version line now say that the version is set in one place.
The version stays at 2.0.0-beta.40.

### How to validate

Smoke:

1. `./bin/dev test tests/tools/dev-cli-tests/platform-pin-rules-tests.cs`. `VersionLineEditAlone_Should_MoveEveryPlatformPin`
   bumps `<Version>` in a temp tree and evaluates the pins with MSBuild.
   `TemplatePack_Should_StampTheLiteralVersionIntoEveryPin` runs the stamp target.
   `LiteralPinInRepository_*` checks that a hand-written literal fails the repo check.
2. `./bin/dev template-smoke`. Expect `Platform CPM pins == 2.0.0-beta.40 (11 pins).`, then
   `Platform pins stay 2.0.0-beta.40 when the app's <Version> is 9.9.9-app.621.`, then
   `Rewrote platform CPM pins → 2.0.0-smoke.`, then `Template smoke SUCCEEDED`.
3. `./bin/dev workflow --mode pr --phase pack`. Expect `Package set verified: 12 packages at 2.0.0-beta.40.`
   Inside the packed `TimeWarp.Architecture` nupkg, `Directory.Packages.props` has 11 literal
   `Version="2.0.0-beta.40"` pins, and `msbuild/timewarp-source-version.props` is not packed.

Gates (final tree):

- `./bin/dev build`: PASS, 0 errors, 0 warnings.
- `./bin/dev test tests/tools/dev-cli-tests/platform-pin-rules-tests.cs`: PASS (12/12).
- `./bin/dev test tests/tools/dev-cli-tests/release-packages-tests.cs`: PASS (CandidateProjectPaths 4/4, which includes the 12-package evaluation and the 618 version-move test; MasterPackages 8/8; Workflow 5/5).
- `./bin/dev test tests/tools/dev-cli-tests/workflow-path-classes-tests.cs`: PASS (all 7 classes).
- `./bin/dev template-smoke`: SUCCEEDED (default variant, final tree).
- `./bin/dev workflow --mode pr --phase pack`: Pipeline SUCCEEDED, package set verified at 12 packages and 2.0.0-beta.40. This ran before the last two edits: a comment-only change in the `#else` branch of `Directory.Packages.props`, and the package-set path addition in `workflow-path-classes.cs`. Neither edit changes what packs.
- `./bin/dev deps check`: not run. No package reference was added or removed. The 11 pins changed form, but they name the same version.

Gates (fix pass 1, review M1; tree at `<Version>2.0.0-beta.41</Version>`):

- `./bin/dev build`: PASS, 0 errors, 0 warnings.
- `./bin/dev test tests/tools/dev-cli-tests/platform-pin-rules-tests.cs`: PASS (13/13, includes the new `GeneratedAppBuildProps_Should_NotSayThePinsReadItsVersion`).
- `./bin/dev template-smoke` (after `self-install`, since `tools/dev-cli` changed): SUCCEEDED. It printed
  `Platform CPM pins == 2.0.0-beta.41 (11 pins).`, `Generated source/Directory.Build.props describes the app's own <Version>.`,
  and `Platform pins stay 2.0.0-beta.41 when the app's <Version> is 9.9.9-app.621.`

### Review

Rounds 1–2, roster general. Round 1 effort 2. Round 2 effort 1, scope the M1 fix (`8a87e3a1c..c788d2802`). Final counts: suggestion 1 fixed (M1), nit 1 wontfix (M2), bugs 0, open 0. Disposition: accepted-exceptions. Paths: `review/review-framework.md`, `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.

M1 is fixed: the template-repository sentences on `<Version>` sit in a `templateRepository` region, the generated app gets an app-version comment, and template-smoke rejects a generated `source/Directory.Build.props` that still names the version read. M2 stays wontfix: the original gate log still says `2.0.0-beta.40` after the audit bump the task allows. The fix-pass gate block above records the `2.0.0-beta.41` tree. Round 2 did not re-run build, test, or audit.

### Fix pass 1 (review M1)

The comment on `<Version>` in `source/Directory.Build.props` ships in the template. Its template-repository text (the 11
pins read this line; editing it moves every pin) now sits in a `templateRepository` region. The `#else` branch is what a
generated app gets: this is the app's own version, and the 11 platform pins are literals written when the template was
packed. `PlatformPinRules.FindAppBuildPropsErrors` fails when the generated `source/Directory.Build.props` still names
`timewarp-source-version.props`, `TimeWarpPlatformVersion`, or `TimeWarpSourceVersion`. Template-smoke runs it
(`AssertAppBuildPropsIsTheApps`) before the app-version bump check. The unit test strips the region from the repository
file the way generation does and checks both sides.

## Learnings

- Misread: the implementer restatement's acceptance line "Version stays 2.0.0-beta.40" drops the task's exception that an audit bump of that one line is allowed and every pin follows. The tree took that exception (`7a3285c98`, `<Version>` is `2.0.0-beta.41`). The pin implementation matches the task.

## Review

- Round 1: Blocked — open M1
- Round 2: Done
## Notes

- The first template-smoke run showed that the template engine's `sourceName` rewrote "TimeWarp.Architecture" in
  the generated app's pin comment ("the SmokeDefault template version"). The `#else` comment no longer uses that
  token.
- `TimeWarpSourceVersion` does not take `/p:Version`, so a smoke pack at a different version still stamps the
  source version. Template-smoke then rewrites the literals to `2.0.0-smoke` as before.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 0a1b1412-29da-4455-9bfa-d1155f0a667a, max-turns 500, Done — 2026-12-16T10:52:47Z
- Review oracle: grok, round 1, effort 2, roster general, 2026-12-16. Open finding M1. M2 wontfix.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a27e80-641c-7111-aea4-296e29033c37, max-turns 120, artifacts general.md, merged.md — 2026-12-16T11:10:42Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session f011c0e3-1fa0-4004-8c14-bb3e5dfdc469, max-turns 500, Done — 2026-12-16T11:24:45Z
- Review oracle: grok, round 2, effort 1, roster general, 2026-12-16. M1 fixed. M2 wontfix. Disposition accepted-exceptions. No new findings.
