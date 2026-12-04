# Round 2 — general
**Date:** 2026-12-05
**Scope reviewed:** delta since round 1 (`3697b8e39..HEAD`): the three M1 test fixes, the updated `## Results` and `### How to validate` / `### Gate record`, the Goal restatement against the original task, and the 37 screenshots named in the review brief.

## Summary

Round 1 M1 is fixed. The gate record now includes `./bin/dev workflow --phase test --group fast` (14 of 15 on the first run) and `--group integration` (6 of 8). The three failures are the renamed wire and member names, and each fix follows the production contract rather than loosening the assertion. `Swatch` serializes `PrimaryColor` and `AccentColor` while the enumeration converter still writes `Red` and `Blue` (the sibling assertion expects `"Green"` for `Color.GreenColor`). The OpenAPI key `authenticatorAttachment` is the camelCase of `RegisteredWith.AuthenticatorAttachment`, and the description matches that property's `Description`. `FormPrefill.DetailsType` looks up a property named `Command`; the test double keeps that name with `[TypeStemIdentifier]` and a non-empty reason, because its command type is `FakeCommand` and the real edit-form actions stay `Command Command`. The Goal restatement now requires the fast and integration groups. The earlier narrowing is already in `## Learnings`. No new issue.

## Resolved prior

### M1 — Severity: bug — Status: fixed
- File: tests/foundation/foundation-domain-tests/enumeration-tests.cs:368; tests/container-apps/web/web-server-integration-tests/open-api-typed-id-tests.cs:120; tests/container-apps/web/web-spa-integration-tests/features/application/form-prefill-convention-tests.cs:172
- Description: Re-checked against the post-fix diff and the gate record. Both required groups ran. The three stale expectations were updated to the renamed contracts, then those three files were rerun. `./bin/dev build` after the edits is recorded as 0 warnings and 0 errors, and `ganda repo audit` is recorded as 42 passed, 0 failed.
- Status: fixed

## Issues

None.
