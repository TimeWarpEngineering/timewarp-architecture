# Round 1 — merged findings
**Date:** 2026-12-17
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

None.

## Duplicates / conflicts

None. One reviewer.

## Evidence

Screenshots viewed and judged as product pages (title against the content, placement, and copy). The dark shots bind `LogoSrcDark` to `icon-512.png`, the square icon the Playwright host used, so the dark mark is that icon. The light shot shows the configured wordmark, `images/timewarp-horizontal.svg`.

- `evidence/time-warp-page.png` — Home, dark, first paint with the framework script aborted (as `evidence/readme.md` states). The page title is TimeWarp.Architecture and the welcome card repeats that name. The mark sits in the app-bar brand slot. The two Unauthorized alerts are the aborted-script capture; the interactive light shot of this same route shows the welcome and account cards without them. The search field is the pre-upgrade first-paint box.
- `evidence/time-warp-page-light.png` — Home after the theme button switches to light. Title TimeWarp.Architecture matches the welcome card. The app bar shows the TIMEWARP wordmark in the same brand slot. Account copy offers Sign in. This is the light side of the same toggle the dark shot started.
- `evidence/time-warp-focused-page.png` — `/Login`, dark, first paint, framework script aborted. The card heading is Sign in and the body is the passkey form (Sign in with a passkey, Create account). The mark is centered above that card, which is the focused-page brand slot. The Unauthorized lines between the mark and the card are the same aborted-script capture.
- `evidence/brand-sample.png` — `/DesignSystem/brand`, dark, signed-in developer. The page title is Design System; the breadcrumb ends at Brand; the card title is Brand. The subtitle states that `LogoSrcDark` is the dark-theme logo and that empty means `LogoSrc` on both themes. The fact line reads `Dark logo: icon-512.png`, matching the bound file, and the card shows that icon. The Usage block is the catalog's hand-written fragment (`white-space: pre; overflow: auto`), the same treatment as the other parts, and it includes the second image bound to `LogoSrcDark`.

## Goal check

The implementer restatement matches the task: optional `LogoSrcDark`, empty means `LogoSrc` on both themes, CSS on `body[data-theme]` so the first paint and the toggle stay in agreement, `/brand.json`, the skill, and the sample. Requirement 4's phrase "does not resolve to a file, the same way it treats `LogoSrc`" is the wording the Spec corrections section already narrows. `BrandOptions.IsAssetReference` is a path-shape rule, and `LogoSrc` is not checked for a file on disk. Applying that same rule to `EffectiveLogoSrcDark` follows "the same way." That is not a misread of the goal. The version checklist stays satisfied by the unreleased `2.0.0-beta.42` already in `source/Directory.Build.props` (newest tag `v2.0.0-beta.41`).
