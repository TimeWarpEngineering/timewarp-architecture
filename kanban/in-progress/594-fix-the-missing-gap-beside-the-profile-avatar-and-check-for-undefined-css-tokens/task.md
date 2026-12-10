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

- [x] `.profile-avatar` gap uses a defined token. Pick by eye against the screenshot
      (`--twe-space-3` 12px or `--twe-space-6` 24px); record which and why in Results.
      Do not add `--twe-space-4` to `tokens.css` just to make this line valid unless the scale
      clearly wants it; say which you chose.
- [x] A build-time check (dev CLI check run by `dev build`, or a test in the fast CI group)
      that fails when any tracked `.css` / `.razor.css` under `source/` references a
      `--twe-*` custom property that no tokens file defines. The failure names the file, line
      and token. Skip `obj/` and `bin/`. FluentUI `--` tokens (non-`twe`) are out of scope.
- [x] The check passes on the fixed tree and fails on the old line (show both in Results).
- [x] `./bin/dev build` clean; `./bin/dev template-smoke` if template output changes.
- [x] Screenshot or Playwright check of the Profile page showing space between avatar and controls.

## Goal (implementer restatement)

The Profile page puts the 56px avatar flush against its controls because `.profile-avatar`
reads `--twe-space-4`, which no stylesheet defines, so `gap` computes to 0. Fix that line with a
token from the existing scale, and add a check that `dev build` runs so a `var(--twe-…)` reference
to a token nothing defines fails before it ships.

Acceptance:

- `.profile-avatar` gap reads a defined spacing token; the choice and the reason are in Results.
  The scale (4, 8, 12, 24, 48) stays as it is.
- `dev build` scans tracked `.css` files under `source/` (not `obj/` or `bin/`) and fails on a
  `var(--twe-x)` with no fallback when no scanned stylesheet declares `--twe-x:`. Each failure line
  names the file, the line, and the token. Non-`--twe-` properties are ignored.
- Results show the check passing on the fixed tree and failing on the old line.
- `./bin/dev build` is clean. The scan's unit tests pass.
- A screenshot of `/profile` shows space between the avatar and the controls.

## Results

The Profile picture section on `/Profile` now has 12px between the avatar and its controls. `.profile-avatar` read `var(--twe-space-4)`, which no stylesheet declares, so `gap` computed to 0; it now reads `--twe-space-3` (12px). I picked 12px by eye against the screenshot: the avatar is 56px, and 12px is the avatar-to-text gap `UserCard` already uses in the sidebar, while 24px (`--twe-space-6`) set the controls apart from a small avatar. The spacing scale (4, 8, 12, 24, 48) is unchanged; no `--twe-space-4` was added. To stop this class of bug, `dev build` now runs a CSS token scan (`tools/dev-cli/services/css-token-scan.cs`) before MSBuild, in the template repo and in generated apps. It reads every tracked `.css` under `source/` (skipping `obj/` and `bin/`), collects every `--twe-name:` declaration, and fails on any `var(--twe-name)` with no fallback that nothing declares, printing `path:line: undefined token --twe-name`. A reference with a fallback (`var(--twe-kpi-min, 160px)`) is a caller hook set by inline style or script, so it passes; comments are ignored. The profile avatar Playwright test also measures the space from the avatar to the requirements line and requires at least 12px.

Scan on the old line (before the CSS fix), `./bin/dev build`:

```
CSS reads --twe-* tokens that no stylesheet declares:
source/container-apps/web/projects/web-spa/features/profiles/pages/ProfilePage.razor.css:8: undefined token --twe-space-4
dev build: FAIL 0 Error(s), 0 Warning(s) in 0.0s
```

Scan on the fixed tree: `CSS token scan passed.` and `dev build: PASS 0 Error(s), 0 Warning(s)`.

The Playwright gap assertion failed on the old line (`ShouldAssertException ... space between the profile avatar and its controls`, profile-avatar-playwright-tests.cs:43) and passes on the fix.

Evidence: [evidence/profile-avatar-section.png](evidence/profile-avatar-section.png) route `/Profile` principal new passkey Member, look at the space between avatar and controls. [evidence/profile-page.png](evidence/profile-page.png) route `/Profile` principal new passkey Member, look at the whole page with the avatar set apart from its controls.

Follow-up note, not changed here: `CredentialList.razor.css:56` reads `var(--twe-text-small, var(--twe-text-body))`. `--twe-text-small` is declared nowhere, so it always uses the 14px body size; the scan allows it because it has a fallback.

### Gates

- `./bin/dev build` — PASS, 0 errors, 0 warnings (scan passed first; before the fix it failed on ProfilePage.razor.css:8 as above).
- `./bin/dev test tests/tools/dev-cli-tests/css-token-scan-tests.cs` — PASS, 8/8 (`CssTokenScan_.Find_Given_`). dev-cli-tests is a project, not a standalone runfile; `dev test <file>` filtered the project to this file's class.
- `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/profile-avatar-playwright-tests.cs` — PASS, 42.4s (FAIL on the old CSS line, as above). Not a standalone runfile; CI runs it nightly with the Playwright suite.
- `./bin/dev template-smoke` — SUCCEEDED (the dev CLI build step and ProfilePage CSS ship in generated apps).
- `./bin/dev deps check` — not run; no package reference changed.

### How to validate

Smoke: run `./bin/dev build`. Expect `CSS token scan passed.` before the MSBuild steps and a PASS verdict. Change `gap: var(--twe-space-3);` in `ProfilePage.razor.css` back to `var(--twe-space-4)` and run `./bin/dev build` again. Expect it to stop before MSBuild with `ProfilePage.razor.css:8: undefined token --twe-space-4`. Sign in and open `/Profile`.

Expect: in the Profile picture section the avatar has a clear 12px gap before the requirements line and the Upload avatar and Copy prompt for AI buttons, as in evidence/profile-avatar-section.png. `./bin/dev test tests/tools/dev-cli-tests/css-token-scan-tests.cs` passes 8/8 and the profile avatar Playwright test passes.

### Review

Round 1, effort 2, roster general. Counts: bug 0, suggestion 0, nit 0 (open 0). Disposition: clean. No wontfix and no escalation. The restatement's check is narrower than the task text; that misread is under `## Learnings` and is not an open finding. Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`. Build, test, and audit were not re-run; they stay with the recorded Results, the host audit node, and CI.

## Learnings

- Misread: the task says the check fails when a tracked `.css` or `.razor.css` under `source/` references a `--twe-*` custom property that no tokens file defines. `## Goal (implementer restatement)` says `dev build` fails on a `var(--twe-x)` with no fallback when no scanned stylesheet declares `--twe-x`. The code follows the restatement. Component-local tokens (`--twe-checkbox-size`, `--twe-ask-inset`) and caller hooks with fallbacks (`--twe-kpi-min`, `--twe-assistant-avatar`, `--twe-text-area-min-block-size`) are already valid CSS, so a tokens-file-only rule that flags every reference would fail this tree. The scan still rejects the undefined `--twe-space-4` that made `gap` compute to 0. Results already name `--twe-text-small`, which has a fallback and is undeclared. The restatement's acceptance list also omits `./bin/dev template-smoke`; Results still record it, because the dev CLI and the profile CSS ship in generated apps. No product change from review.

## Session

- implementer-claude (claude-opus-5-5): fixed the gap with `--twe-space-3`, added `CssTokenScan` to `dev build` with unit tests, added the Playwright gap assertion, captured evidence from the in-memory Playwright host with a temporary screenshot line that is not committed (2026-12-10)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session a18c8ca7-3d54-4e35-acef-09a0abae9fb5, max-turns 500, Done — 2026-12-10T09:29:56Z
- implementer-claude (claude-opus-5-5): evidence gate fix: renamed evidence/profile.png to evidence/profile-page.png, the name the gate expects for ProfilePage.razor.css, and updated the readme line and Results link (2026-12-10)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session ee88ba28-ef97-4bf2-97b4-48f2b1cffd1c, max-turns 500, Done — 2026-12-10T09:30:29Z
- Review oracle: Grok 4.7, headless ganda task work, print mode, effort 2, roster general, round 1, clean (2026-12-10). No vendor session id was on the prompt.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a25f4a-4e7c-7222-8960-d394e9d8c697, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-10T09:41:00Z

## Review

- Round 1: Done
