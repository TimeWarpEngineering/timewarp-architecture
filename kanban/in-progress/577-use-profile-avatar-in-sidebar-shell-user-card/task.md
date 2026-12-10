# Use profile avatar in sidebar ShellUserCard

## Description

`ProfilePage.razor`, `HomePage.razor`, and the account menu `Profile.razor` all render `ProfileState.ProfileResponse?.Avatar`, while the bottom-left sidebar `ShellUserCard` renders `UserCard`, which always shows the initials-only `Avatar` circle (for example, `M` beside `Member`). Update `UserCard` and `ShellUserCard` so the sidebar displays the same profile avatar image when available, falling back to the initials circle before profile data loads or when no image is supplied.

## Goal (implementer restatement)

The sidebar identity row should show the same profile picture the profile page, home page, and account menu already show. `UserCard` gains an optional image address. When that address has text, the card paints a 32×32 circular photo and hides it from assistive tech, because the name next to it is the label (including when the narrow rail clips the name down to a pixel). When the address is missing or blank, the card keeps the initials circle. The card stays a leaf with no services: the photo is a plain image element, not a FluentUI avatar. `ShellUserCard` feeds both of its cards from `ProfileState.ProfileResponse?.Avatar`, so the picture appears once the profile loads and the initials stay until then. The design-system sample shows both forms. Render tests pin the fallback, the photo markup, and that the shell card switches to the photo when the profile snapshot arrives.

## Propagation

likely

## Requirements

1. Add an optional `[Parameter] public string? Image { get; set; }` parameter to `source/container-apps/web/projects/web-spa/components/composites/UserCard.razor`.
2. When `Image` is non-whitespace, render a 32×32 circular avatar image in place of `<Avatar Name="@Name" />` (decorative: `alt=""` and `aria-hidden="true"`, since the user's name is rendered right beside it and serves as the accessible name, including in the collapsed 68px nav rail). When `Image` is null or whitespace, keep rendering `<Avatar Name="@Name" />`.
3. Keep `UserCard` a Tier-1 zero-service leaf component so `tests/container-apps/web/web-spa-integration-tests/components/user-card-render-tests.cs` continues to render it with a bare `ServiceCollection` (use a native `<img class="twe-user-card__avatar" ... />` styled in `UserCard.razor.css` with `width: 32px; height: 32px; border-radius: 50%; object-fit: cover; flex-shrink: 0;` rather than introducing a FluentUI service dependency into `UserCard`, and keep `Avatar.razor` initials-only per its Design region).
4. Pass `Image="@ProfileState.ProfileResponse?.Avatar"` from `source/container-apps/web/projects/web-spa/components/ShellUserCard.razor` to both `<UserCard>` branches (`CanOpenProfile` true and false).
5. Verify the narrow 68px nav-rail layout (`@container twe-shell-nav style(--twe-nav-rail: 1)`) centers the image cleanly without distortion or clipping.
6. Update the Design region comments in `UserCard.razor` and `ShellUserCard.razor`, and update `source/container-apps/web/projects/web-spa/features/design-system/samples/UserCardSample.razor` if helpful to demonstrate the image variant alongside the initials fallback.
7. Add/update unit render tests in `tests/container-apps/web/web-spa-integration-tests/components/user-card-render-tests.cs` covering both the initials fallback (no `Image` / whitespace `Image`) and the `Image` rendering (including `aria-hidden="true"`, `alt=""`, no `<style>` tag), and verify `time-warp-page-render-tests.cs` / shell Playwright tests stay green.

## Checklist

- [x] Add optional `Image` parameter and circular `<img>` branch + CSS in `UserCard.razor` / `UserCard.razor.css`
- [x] Pass `Image="@ProfileState.ProfileResponse?.Avatar"` from `ShellUserCard.razor`
- [x] Update Design region comments and `UserCardSample.razor` (if applicable)
- [x] Add render tests in `user-card-render-tests.cs` and verify shell tests pass
- [x] Run `./bin/dev build` and targeted tests (0 warnings, 0 errors)
- [x] Record `## Results` and `### How to validate`

## Results

The sidebar user card now shows the signed-in profile picture when that snapshot has one, and keeps the initials circle until the picture arrives or when the address is blank. `UserCard` takes an optional `Image` and paints a native 32px circular image, so the card stays a leaf with no services. `ShellUserCard` passes `ProfileState.ProfileResponse?.Avatar` into both cards. In the 68px nav rail that circle stays 32×32, `object-fit: cover`, and centered in the column.

Evidence: [shell-user-card.png](evidence/shell-user-card.png) (route `/`), [user-card.png](evidence/user-card.png), [user-card-sample.png](evidence/user-card-sample.png), and [user-card-usage.png](evidence/user-card-usage.png) (route `/DesignSystem/user-card`), plus [home.png](evidence/home.png), [home-user-card.png](evidence/home-user-card.png), and [home-nav-rail.png](evidence/home-nav-rail.png). Index: [evidence/readme.md](evidence/readme.md). Captured with playwright-cli from `aspire start --isolated` because another worktree already held ingress `63610`. Signed in with a new passkey (display name Member) and granted Developer on that principal so the sample route would open. The rail shot is a 1100×800 viewport: the picture is 32×32 and its center matches the column center, while the name text stays Member at one pixel wide.

Review round 1 fix pass: M1 fixed. The design-system image row now uses an inline SVG person silhouette on a light blue background, so it reads as a picture next to the brand-fill initials circles. The row is Grace Hopper with `grace@example.test`, and it opens the profile page like the first row. M2 fixed. The Usage snippet now matches that row and shows the real source, `Image="@ProfileState.ProfileResponse?.Avatar"`, instead of an address that does not load. `user-card.png` and `user-card-sample.png` were re-captured, and `user-card-usage.png` was added for the snippet.

Review disposition: **clean**, 2 rounds. Round 1: effort 2, roster general. Round 2: effort 1, roster general. Final counts: bug 0, suggestion 1 fixed (M1), nit 1 fixed (M2), 0 open, 0 wontfix. Round 2 re-verified M1 and M2 from the fix diff and the re-captured evidence (`shell-user-card.png`, `user-card.png`, `user-card-sample.png`, `user-card-usage.png`) and found nothing new. Artifacts: [review-framework.md](review/review-framework.md), [round-2/merged.md](review/round-2/merged.md), [disposition.md](review/disposition.md).

### How to validate

Smoke: Sign in and look at the card pinned under the nav. Narrow the window to 1100px (or collapse the nav) and look again. Open `/DesignSystem/user-card`.

Expect: The sidebar circle is the profile picture, 32px and round, with the name still beside it. In the 68px rail the picture stays round and sits in the middle of the column, and the name remains the accessible name. The design-system sample shows two initials circles and a third row (Grace Hopper) with a person-silhouette picture. That row is a button that opens the profile page. The Usage snippet is the same Grace Hopper row with `Image="@ProfileState.ProfileResponse?.Avatar"`.

These test files are not standalone runfiles (no `#if !JARIBU_MULTI` guard). `./bin/dev test <file>` runs each class through the project filter. CI runs the same projects.

- `./bin/dev build` — PASS 0 Error(s), 0 Warning(s) in 69.4s
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/components/user-card-render-tests.cs` — PASS `UserCardRender_.UserCard_Should_` in 10.2s (rerun after the empty `alt` field; the first run failed because a markup `alt=""` is omitted)
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/components/time-warp-page-render-tests.cs` — PASS `TimeWarpPageRender_.TimeWarpPage_Should_` in 10.4s (same rerun)
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/design-system/design-system-page-contract-tests.cs` — PASS `DesignSystemPageContract_.DesignSystemPage_Should_` in 10.2s
- `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/shell-nav-playwright-tests.cs` — PASS `ShellNavPlaywright_.NavWidth_Given_Shell` in 38.4s
- `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/narrow-shell-playwright-tests.cs` — PASS `NarrowShellPlaywright_.NarrowShell_Given_PhoneAndDesktop` in 44.2s
- Fix pass round 1: `./bin/dev build` — PASS 0 Error(s), 0 Warning(s) in 123.0s
- Fix pass round 1: `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/design-system/design-system-page-contract-tests.cs` — PASS `DesignSystemPageContract_.DesignSystemPage_Should_` in 10.5s (covers `UserCardSample` and the part table)

## Session

- Created: 1117327 (2026-12-06)
- Implementation: 01a25d68 (2026-12-10)
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a25d68-6ffe-7973-a289-a18499fb8120, max-turns 500, Done — 2026-12-10T01:10:37Z
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a25d80-950e-71e2-9f62-b430940a51c4, max-turns 500, Done — 2026-12-10T01:22:38Z
- Review oracle round 1: reviewer Claude Opus 5.5 (claude-opus-5-5), effort 2, roster general, turn cap 120. Findings M1 (suggestion) and M2 (nit) are open, so a fix pass was requested — 2026-12-10
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 9bbb3268-a816-4f03-bd21-bd613315ccdd, max-turns 120, artifacts general.md, merged.md — 2026-12-10T01:24:05Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 59a01a30-ab19-4d3f-9b3f-493b4153b0bf, max-turns 500, Done — 2026-12-10T01:31:58Z
- Review oracle round 2: reviewer Claude Opus 5.5 (claude-opus-5-5), effort 1, roster general, turn cap 80. Artifacts round-2/general.md, round-2/merged.md, disposition.md. Disposition clean, 0 open — 2026-12-10

## Review

- Round 1: Blocked — open M1, M2
- Round 1 fix pass: M1 and M2 fixed (implement-fix-2, 2026-12-10)
- Round 2: Done
## Notes

- Key files:
  - `source/container-apps/web/projects/web-spa/components/ShellUserCard.razor`
  - `source/container-apps/web/projects/web-spa/components/composites/UserCard.razor`
  - `source/container-apps/web/projects/web-spa/components/composites/UserCard.razor.css`
  - `source/container-apps/web/projects/web-spa/components/elements/Avatar.razor`
  - `source/container-apps/web/projects/web-spa/features/design-system/samples/UserCardSample.razor`
  - `tests/container-apps/web/web-spa-integration-tests/components/user-card-render-tests.cs`
  - `tests/container-apps/web/web-spa-integration-tests/components/time-warp-page-render-tests.cs`
  - `tests/container-apps/web/web-spa-playwright-tests/shell-nav-playwright-tests.cs`
  - `tests/container-apps/web/web-spa-playwright-tests/narrow-shell-playwright-tests.cs`
- Because `ShellUserCard` already subscribes to `ProfileState` via `BaseComponent`, once custom profile avatar uploads land (task 578), updating `ProfileState.ProfileResponse.Avatar` will update the sidebar card automatically.
