# Round 2 — merged findings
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
- Description: Opportunity (documentation drift). The `<Version>` comment shipped in the template and told a generated app that editing that line moves the 11 platform pins.
- Suggestion: Put the template-repository sentences in a `<!--#if (templateRepository)-->` region, and ship a comment that this `<Version>` is the app's version and the platform pins are the literals the pack wrote. Recurrence: a template-smoke assert that the generated `source/Directory.Build.props` does not say the pins read that line.
- Source: general
- Disposition notes: fixed, verified round 2, 2026-12-16. Lines 11–18 are the template-repository comment; lines 19–22 are the app comment. `templateRepository` is computed `(false)` (`.template.config/template.json`). `FindAppBuildPropsErrors` rejects the read's names; `AssertAppBuildPropsIsTheApps` runs it in template-smoke; `GeneratedAppBuildProps_Should_NotSayThePinsReadItsVersion` strips the region and checks both sides. Recorded fix-pass gates: build PASS, pin-rule tests 13/13, template-smoke SUCCEEDED with `Generated source/Directory.Build.props describes the app's own <Version>.` at `2.0.0-beta.41`.

### M2 — Severity: nit — Status: wontfix
- File: kanban/in-progress/621-platform-pins-read-one-version-property-and-the-template-pack-stamps-the-literal/work.md:46
- Description: The original `## Results` and `### How to validate` still say the version stays at `2.0.0-beta.40` after audit commit `7a3285c98` set `<Version>` to `2.0.0-beta.41`. The fix pass added a separate gate block that records build, the pin-rule tests, and template-smoke on the `2.0.0-beta.41` tree. No gate was re-run for this finding in round 2.
- Suggestion: Leave the original gate log as the implementer's record of the pre-audit tree.
- Source: general
- Disposition notes: wontfix, reviewer, round 1, kept in round 2. The task allows that one-line audit bump, and the pins read it. The fix-pass block is the record for the later tree. The pre-audit sentences stay as that run's log.

## Duplicates / conflicts

- One reviewer. Prior IDs carried forward. No new findings.

## Evidence

The review prompt listed no screenshots under `evidence/`. The task kitchen has no `evidence/` directory and no screenshot files. None were viewed.
