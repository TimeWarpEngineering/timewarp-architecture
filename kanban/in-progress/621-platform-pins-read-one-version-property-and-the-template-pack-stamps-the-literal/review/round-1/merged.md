# Round 1 — merged findings
**Date:** 2026-12-16
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 0 | 1 |

## Issues

### M1 — Severity: suggestion — Status: fixed
- File: source/Directory.Build.props:11
- Description: Opportunity (documentation drift). Trigger: the template pack includes `source/**` (`timewarp-architecture-template.csproj` content include), so this comment is the generated app's `source/Directory.Build.props`. It says the 11 platform pins read this element's value and that editing the line moves every pin. In the generated app the stamp has already written literals (`TimeWarpStampPlatformPins`), `templateRepository` is computed `(false)` (`.template.config/template.json`), and `AssertPinsIgnoreAppVersionAsync` bumps the app `<Version>` to `9.9.9-app.621` to prove the pins stay. The generated `Directory.Packages.props` `#else` comment (lines 56–58) says those pins stay on the platform release. Impact: the file an app author edits for the app's own version states the template repository's rule.
- Suggestion: Put the template-repository sentences in a `<!--#if (templateRepository)-->` region, and ship a comment that this `<Version>` is the app's version and the platform pins are the literals the pack wrote. Recurrence: a template-smoke assert that the generated `source/Directory.Build.props` does not say the pins read that line.
- Source: general
- Disposition notes: fixed, implementer, 2026-12-16. Template-repository text in a `templateRepository` region; the generated app gets an app-version comment. Recurrence: `PlatformPinRules.FindAppBuildPropsErrors`, run by template-smoke (`AssertAppBuildPropsIsTheApps`) and by `GeneratedAppBuildProps_Should_NotSayThePinsReadItsVersion`.

### M2 — Severity: nit — Status: wontfix
- File: kanban/in-progress/621-platform-pins-read-one-version-property-and-the-template-pack-stamps-the-literal/work.md:46
- Description: The recorded gates do not mention audit commit `7a3285c98` (2026-12-16 17:57 +0700), five minutes after the Results commit `2674bd6d7`. That commit changes only `<Version>` in `source/Directory.Build.props` from `2.0.0-beta.40` to `2.0.0-beta.41`. `### How to validate` and `## Results` still say the version stays at `2.0.0-beta.40` and quote smoke and pack lines at that version. No gate was re-run for this finding. Task.md allows this bump when it is the only edit and the pins follow. The pins are `$(TimeWarpPlatformVersion)` from that line. `VersionLineEditAlone_Should_MoveEveryPlatformPin`, `SourceVersionEdit_Should_MoveTheTemplateVersion`, and `TemplatePack_Should_StampTheLiteralVersionIntoEveryPin` read or edit the live line and were recorded passing on this code. No product path hardcodes `2.0.0-beta.40`.
- Suggestion: Leave the gate log as the implementer's record of the pre-audit tree. The version-line tests are the coverage of this one-line bump.
- Source: general
- Disposition notes: wontfix, reviewer, 2026-12-16. The task says an audit bump of this one line stands alone and the pins follow. The three version-line tests are that proof. A full template-smoke or pack re-run would re-read the same line. The Results sentences that still say `2.0.0-beta.40` stay as the pre-audit gate log.

## Duplicates / conflicts

- One reviewer. Nothing to collapse.

## Evidence

The review prompt listed no screenshots under `evidence/`. The task kitchen has no `evidence/` directory and no screenshot files. None were viewed.
