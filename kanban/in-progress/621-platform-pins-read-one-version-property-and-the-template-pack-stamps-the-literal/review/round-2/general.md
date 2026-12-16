# Round 2 — general
**Date:** 2026-12-16
**Scope reviewed:** product delta `8a87e3a1c..c788d2802` (review M1). Rubric: `tw-review-standards` Evidence policy and Review rubric.

## Summary

The template-repository sentences on `<Version>` in `source/Directory.Build.props` now sit in a `<!--#if (templateRepository)-->` region. `templateRepository` is the computed symbol `(false)` in `.template.config/template.json`, so a generated app keeps the `#else` comment: this line is the app's own version, and the 11 platform pins are the literals written when the template was packed. That comment matches the stamp in `TimeWarpStampPlatformPins` and the `#else` pin comment in `Directory.Packages.props`. It does not contain the `sourceName` token `TimeWarp.Architecture`.

`PlatformPinRules.FindAppBuildPropsErrors` fails when the generated `source/Directory.Build.props` still contains `timewarp-source-version.props`, `TimeWarpPlatformVersion`, or `TimeWarpSourceVersion`. In this file only the first marker appears, and only inside the stripped region. Template-smoke runs the check (`AssertAppBuildPropsIsTheApps`) after the literal-pin check and before the app-version bump. The unit test strips the region from the repository file and checks both sides. The recorded fix-pass build, the 13 pin-rule tests (including `GeneratedAppBuildProps_Should_NotSayThePinsReadItsVersion`), and template-smoke (which printed the new success line at `2.0.0-beta.41`) cover that path. No new issues. M2 stays wontfix.
