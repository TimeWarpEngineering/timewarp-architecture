# Round 1 — general
**Date:** 2026-12-10
**Scope reviewed:** branch vs master: `ShellUserCard.razor`, `UserCard.razor`, `UserCard.razor.css`, `components/overview.md`, `design-system-parts.cs`, `UserCardSample.razor`, `user-card-render-tests.cs`, `time-warp-page-render-tests.cs`, and the kitchen evidence.

## Summary

`UserCard` gains an optional `Image`. A non-blank value paints a native 32px circular `img` with empty `alt` and `aria-hidden`; a blank value keeps `Avatar`. The card still uses no services. `ShellUserCard` passes `ProfileState.ProfileResponse?.Avatar` to both branches, so the sidebar matches the profile page, home page, and account menu once the snapshot loads. Render tests cover the blank and whitespace fallback, the image markup, and the shell switching from initials to the photo when the snapshot arrives. The recorded build and the targeted test and Playwright runs cover the change. The screenshots confirm the sidebar at 240px and in the 68px rail. The product change is correct. The two findings are both on the design-system page: its image sample does not look like a picture, and its usage snippet matches none of the rendered rows.

Checked and not a finding:
- `ProfileResponse.Avatar` is guarded non-empty (`get-profile-contracts.cs:66`), so after load the card always shows a picture. That is the default Person image when nobody has uploaded one, which matches the other three profile surfaces (they fall back to `ProfileState.FallbackAvatar`).
- The `DecorativeAlt` field workaround is explained in the Design region, and `alt=""` is pinned by the leaf render test, so a regression would fail.
- `ShellUserCard` rerenders on `ProfileState` changes through `BaseComponent`. The page render test pins the initials → photo change.
- No existing Playwright or render test asserts `.twe-avatar` inside the shell card (searched `tests/` for `twe-avatar|ShellUserCard`), so no existing test was loosened.

## Issues

### Issue 1 — Severity: suggestion
- File: source/container-apps/web/projects/web-spa/features/design-system/samples/UserCardSample.razor:7
- Description: `SampleAvatar` is a plain circle filled `#55409c`, which is the brand fill the initials circle already uses. In `evidence/user-card.png` and `evidence/user-card-sample.png` the third row looks like an initials circle with the letters missing, like a broken avatar. It does not show a picture replacing the initials, which is what Requirement 6 and the page's own subtitle say it demonstrates. The detail line `Photo` is a label for the reviewer, not the kind of detail the card shows elsewhere (email, `Signed in`).
- Suggestion: Use an inline SVG data URI that reads as a picture and differs from the brand fill (for example a person silhouette or a two-tone image with a contrasting background). Keep it inside the design-system slice and do not reference `ProfileState` from it (TWA0009). Give the row a realistic detail such as `ada@example.test`, or make the detail say the row shows the picture form.
- Status: open

### Issue 2 — Severity: nit
- File: source/container-apps/web/projects/web-spa/features/design-system/design-system-parts.cs:241
- Description: The Usage snippet now reads `Image="https://example.test/ada.png" OnClick=...`, which matches none of the three rendered rows: the clickable row has no image, and the image row has no click. A reader who copies it gets a broken image.
- Suggestion: Make the snippet match the row it describes. Either add `OnClick` to the image row and keep the snippet, or show the image usage with a working source.
- Status: open
