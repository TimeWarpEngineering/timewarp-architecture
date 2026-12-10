# Round 1 — general
**Date:** 2026-12-10
**Scope reviewed:** branch `task/594-fix-the-missing-gap-beside-the-profile-avatar-and` vs `master`, plus `evidence/profile-page.png` and `evidence/profile-avatar-section.png`.

## Summary

`.profile-avatar` now uses `var(--twe-space-3)` (12px). The spacing scale is unchanged, and `--twe-space-4` was not added. `dev build` runs `CssTokenScan` before MSBuild. The scan reads tracked `source/*.css` (git pathspec, which on this git includes nested `*.razor.css`), skips `obj/` and `bin/` segments, treats any `--twe-name:` in those files as a declaration, and reports `path:line: undefined token --twe-name` for a `var(--twe-name)` that has no fallback and no declaration. Comments are blanked first. Non-`--twe-` properties are ignored.

The profile page screenshot shows the 56px avatar to the left of the requirements line and the Upload avatar and Copy prompt for AI buttons, with a visible gap. The Playwright assertion measures that same horizontal distance and requires at least 12px. Results record the scan failing on the old line and passing after the fix, `./bin/dev build` clean, the scan tests 8/8, the Playwright file passing, and `./bin/dev template-smoke` succeeding.

The restatement narrows and widens the check relative to the task text. That mismatch is a misread under `## Learnings`. It is not a finding: a tokens-file-only rule, or a rule that flags every `var()` including fallbacks, would fail this tree on component-local tokens and caller hooks that are already valid CSS. The invalid-at-computed-value case (the profile gap) is what the scan rejects, and Results name the leftover `--twe-text-small` fallback.

Recorded gates cover the diff. No build, test, audit, or hook was re-run.

One targeted command checked a suspected pathspec hole: `git ls-files -- source/*.css`. It listed nested files, including `ProfilePage.razor.css` and `wwwroot/css/tokens.css`. The suspicion was wrong, so it is not a finding.

## Issues

<!-- No issues. -->
