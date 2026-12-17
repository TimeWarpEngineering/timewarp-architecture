# Round 1 — general
**Date:** 2026-12-17
**Scope reviewed:** branch `task/630-brand-has-a-logo-for-dark-theme` vs `master`, the code the logo reaches (app bar, focused pages, brand sample, `/brand.json`, validator), and the four screenshots under `evidence/`. Rubric: `tw-review-standards` Evidence policy and Review rubric.

## Summary

`BrandOptions.LogoSrcDark` is optional and empty by default. When it is set, `TimeWarpPage`, `TimeWarpFocusedPage` (login, logout, and the Microsoft 365 chooser), and the design-system Brand card each render a second image, and isolated CSS shows one of the two from `body[data-theme="dark"]`. That attribute is the same one `BrandThemeScript` sets before the body paints and the theme button flips, so the pick does not wait for WebAssembly. `/brand.json` writes the key, and the validator applies `IsAssetReference` to `EffectiveLogoSrcDark`, which is the rule `LogoSrc` already uses. The recorded build, targeted tests, skill lint, and audit cover this change. No findings.
