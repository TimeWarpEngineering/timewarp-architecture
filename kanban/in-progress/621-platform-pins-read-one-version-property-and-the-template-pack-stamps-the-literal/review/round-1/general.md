# Round 1 — general
**Date:** 2026-12-16
**Scope reviewed:** branch `task/621-platform-pins-read-one-version-property-and-the` vs merge-base `0514f437` (version props, pin stamp, pin rules, template-smoke, workflow pack paths, docs). Rubric: `tw-review-standards` Evidence policy and Review rubric.

## Summary

The 11 platform pins in root `Directory.Packages.props` read `$(TimeWarpPlatformVersion)`, which `msbuild/timewarp-source-version.props` fills from the one `<Version>` line. `TimeWarpStampPlatformPins` rewrites that token to the source version in the file the template packs, and the `templateRepository` region that defines the property is stripped at generation. `PlatformPinRules.ReportRepository` guards this repo; `Report` plus the app-version bump guard a generated app. The recorded pin tests, build, template-smoke, and pack match that shape. Two issues: the version-line comment ships into generated apps and states the template-repo rule there, and the Results text still says `2.0.0-beta.40` after the audit bump the task allows.

## Issues

### Issue 1 — Severity: suggestion
- File: source/Directory.Build.props:11
- Description: Opportunity (documentation drift). Trigger: the template pack includes `source/**` (`timewarp-architecture-template.csproj` content include), so this comment is the generated app's `source/Directory.Build.props`. It says the 11 platform pins read this element's value and that editing the line moves every pin. In the generated app the stamp has already written literals (`TimeWarpStampPlatformPins`), `templateRepository` is computed `(false)` (`.template.config/template.json`), and `AssertPinsIgnoreAppVersionAsync` bumps the app `<Version>` to `9.9.9-app.621` to prove the pins stay. The generated `Directory.Packages.props` `#else` comment (lines 56–58) says those pins stay on the platform release. Impact: the file an app author edits for the app's own version states the template repository's rule.
- Suggestion: Put the template-repository sentences in a `<!--#if (templateRepository)-->` region, and ship a comment that this `<Version>` is the app's version and the platform pins are the literals the pack wrote. Recurrence: a template-smoke assert that the generated `source/Directory.Build.props` does not say the pins read that line.
- Status: open

### Issue 2 — Severity: nit
- File: kanban/in-progress/621-platform-pins-read-one-version-property-and-the-template-pack-stamps-the-literal/work.md:46
- Description: The recorded gates do not mention audit commit `7a3285c98` (2026-12-16 17:57 +0700), five minutes after the Results commit `2674bd6d7`. That commit changes only `<Version>` in `source/Directory.Build.props` from `2.0.0-beta.40` to `2.0.0-beta.41`. `### How to validate` and `## Results` still say the version stays at `2.0.0-beta.40` and quote smoke and pack lines at that version. No gate was re-run for this finding. Task.md allows this bump when it is the only edit and the pins follow. The pins are `$(TimeWarpPlatformVersion)` from that line. `VersionLineEditAlone_Should_MoveEveryPlatformPin`, `SourceVersionEdit_Should_MoveTheTemplateVersion`, and `TemplatePack_Should_StampTheLiteralVersionIntoEveryPin` read or edit the live line and were recorded passing on this code. No product path hardcodes `2.0.0-beta.40`.
- Suggestion: Leave the gate log as the implementer's record of the pre-audit tree. The version-line tests are the coverage of this one-line bump.
- Status: open
