# Round 3 — general
**Date:** 2026-12-17
**Scope reviewed:** the delta since round 2, which is commit `ab1634f5f` (fix-3) and the `work.md` edits in `ab1634f5f` and `f83977590`. Product files: `design-system-page-contract-test-fixture.cs` and `design-system-name-guard-generation-tests.cs`.

## Summary

PR #830's `template-smoke` job failed on run 49932433372 (head `ce25bf9a1`). The job had one error: `IDE2000: Avoid multiple blank lines` at `SmokeDefault/.../design-system-page-contract-test-fixture.cs(227,1)`. The `#if templateRepository` helper region had a blank line on both sides. Generation strips the region, and the two blank lines met. Fix-3 removes the blank line before the region, so one blank line survives. The generation probe now asserts that neither generated contract file contains `\n\n\n`. Both files are LF (`file` reports ASCII/UTF-8 text with no CRLF), so the check matches what the analyzer sees. The other three `templateRepository` regions (two in `design-system-page-contract-tests.cs`, one in the csproj) do not leave a double blank line. The tests-file region at line 266 leaves a blank line between two closing braces (`}` blank `}`). That is IDE2002, whose option (`dotnet_style_allow_blank_lines_between_consecutive_braces_experimental`) is not set in any `.editorconfig`, so it defaults to allowed and does not fire. In the template repository the helper now directly follows the previous member, with no blank line. No StyleCop rule needs one there, and the recorded build is 0/0. The goal restatement still matches the task. There is no misread.

## Issues

### Issue 1 — Severity: nit
- File: kanban/in-progress/626-the-crunchit-name-guard-stays-out-of-generated-apps/work.md:11
- Description: `## Results` says stripping the region leaves no double blank line "and the generated app builds". The gate that failed was `dev template-smoke`, and the record has no `dev template-smoke` run after fix-3. The probe still "does not restore, build, or run the generated SPA tests". The build claim is an inference from the probe's `\n\n\n` assertion, not a recorded result.
- Suggestion: Record a `./bin/dev template-smoke` run, or reword the claim to what the probe shows.
- Status: open
