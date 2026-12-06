# Use profile avatar in sidebar ShellUserCard

## Description

`ProfilePage.razor`, `HomePage.razor`, and the account menu `Profile.razor` all render `ProfileState.ProfileResponse?.Avatar`, while the bottom-left sidebar `ShellUserCard` renders `UserCard`, which always shows the initials-only `Avatar` circle (for example, `M` beside `Member`). Update `UserCard` and `ShellUserCard` so the sidebar displays the same profile avatar image when available, falling back to the initials circle before profile data loads or when no image is supplied.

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

- [ ] Add optional `Image` parameter and circular `<img>` branch + CSS in `UserCard.razor` / `UserCard.razor.css`
- [ ] Pass `Image="@ProfileState.ProfileResponse?.Avatar"` from `ShellUserCard.razor`
- [ ] Update Design region comments and `UserCardSample.razor` (if applicable)
- [ ] Add render tests in `user-card-render-tests.cs` and verify shell tests pass
- [ ] Run `./bin/dev build` and targeted tests (0 warnings, 0 errors)
- [ ] Record `## Results` and `### How to validate`

## Session

- Created: 1117327 (2026-12-06)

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
