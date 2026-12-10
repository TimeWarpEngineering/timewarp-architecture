# Fix the missing gap beside the profile avatar and check for undefined CSS tokens

## Description

On the Profile page, the "Profile picture" section renders the avatar flush against the
requirements text and the Upload avatar button: no horizontal space between them.

Cause: `source/container-apps/web/projects/web-spa/features/profiles/pages/ProfilePage.razor.css`
line 8 sets `.profile-avatar { gap: var(--twe-space-4); }`. `--twe-space-4` is not defined.
`wwwroot/css/tokens.css` defines only `--twe-space-1`, `-2`, `-3`, `-6`, `-12`. An undefined
custom property makes `gap` invalid at computed-value time, so it falls back to 0. This is the
only use of `--twe-space-4` in the repo.

Per AGENTS.md ("When two things must agree, ... add a build check"), also stop this class of bug:
a `var(--twe-…)` reference to a token that `tokens.css` does not define.

## Checklist

- [ ] `.profile-avatar` gap uses a defined token. Pick by eye against the screenshot
      (`--twe-space-3` 12px or `--twe-space-6` 24px); record which and why in Results.
      Do not add `--twe-space-4` to `tokens.css` just to make this line valid unless the scale
      clearly wants it; say which you chose.
- [ ] A build-time check (dev CLI check run by `dev build`, or a test in the fast CI group)
      that fails when any tracked `.css` / `.razor.css` under `source/` references a
      `--twe-*` custom property that no tokens file defines. The failure names the file, line
      and token. Skip `obj/` and `bin/`. FluentUI `--` tokens (non-`twe`) are out of scope.
- [ ] The check passes on the fixed tree and fails on the old line (show both in Results).
- [ ] `./bin/dev build` clean; `./bin/dev template-smoke` if template output changes.
- [ ] Screenshot or Playwright check of the Profile page showing space between avatar and controls.
