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
