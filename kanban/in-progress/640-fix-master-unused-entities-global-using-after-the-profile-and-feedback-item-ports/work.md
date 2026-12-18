## Goal (implementer restatement)

Fix master: unused Entities global using after the Profile and FeedbackItem ports

1. Remove the unused global using (or move it to the files that still need it), so `dev build` is 0/0 on master's tree.
2. Check the other web projects' `global-usings.cs` for directives the 636 ports left unused, and fix them the same way.
3. `dev template-smoke --matrix`: the generated apps carry this file, and a flag-off variant may still need the directive.
- Unused directive removed; `dev build` 0/0
- Other global-usings files checked
- `dev template-smoke --matrix`
- `ganda repo audit`

## Session

- 2026-12-18. Implementing task 640 in the claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-18T10:33:56Z
- Review oracle: tw-implementation-review, effort 1, roster general (Claude Opus 5.5, claude-opus-5-5), round 1, disposition clean — 2026-12-18
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 3cf7483e-fb9e-45c4-8f01-cb115329311e, max-turns 80, artifacts general.md, merged.md, disposition.md — 2026-12-18T10:35:43Z

## Review

- Round 1: Done

## Notes

- Checked all seven web global-usings files. Web-infrastructure still needs TimeWarp.Foundation.Entities for EntityVersion.Next in the principal and site settings stores. No other unused imports surfaced.
- The first matrix run found CS0234 only in SmokeNoPostgres. The template excluded Feedback but kept its two model definition tests. Verified the regenerated default app includes both tests and the no-Postgres app omits both.
- The import defines no type and has no standalone test. The two Feedback model definition tests lack the `#if !JARIBU_MULTI` guard and run through the project in CI.

## Results

Remove the unused TimeWarp.Foundation.Entities import from web-domain to fix IDE0005 after Profile and FeedbackItem moved to generated partials. Exclude Feedback model definition tests alongside the Feedback feature when generating apps without Postgres so those tests never reference absent models.

### How to validate

- Smoke with `./bin/dev build`. Expect a clean build. Passed with 0 errors and 0 warnings.
- Smoke with `./bin/dev template-smoke --matrix`. Expect all eight variants to build and pass their generated tests. All eight passed after the no-Postgres fix.
- Run `ganda repo audit --fix`. Expect no failures or warnings. Passed all 47 checks with 0 warnings.

### Review disposition

- Rounds: 1. Roster: general. Effort: 1 (by-diff budget, 42 lines). Scope: 6c1df77f2..095b1b600.
- Final counts: bug 0, suggestion 0, nit 0 (open 0, fixed 0, wontfix 0).
- Disposition: clean. No wontfix and no escalations.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.
