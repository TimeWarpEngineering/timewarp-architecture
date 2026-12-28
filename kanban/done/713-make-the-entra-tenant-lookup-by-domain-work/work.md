## Goal (implementer restatement)

- Make the Entra tenant lookup by domain work.
- Propagation required.
- Ask the v2 address. Keep `EntraIssuer` strict and do not accept the v1 issuer.
- The fake reply in the tests depends on the address it is asked at. The v1 address answers with a v1 issuer, as Microsoft does.
- A resolver that asks the wrong address must fail a test.
- Confirm with one real lookup of `contoso.com` by hand and record the result.
- Automated tests do not call Microsoft.
- Change the test fake first and see the lookup test fail.
- Use the v2 address.
- Correct the Design region, and `overview.md` if it names the address.
- Record the real lookup.
- Leave the layout of the page and where errors appear to task 714.

## Session

Task 713 implementer, 2026-12-28.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-28T12:08:55Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session cb7ba89a-526a-4e63-9869-5dfc4304c7db, max-turns 80, artifacts verdict.json — 2026-12-28T12:10:52Z

## Review

- Round 1: Done

## Notes

- Before changing the resolver, ran `./bin/dev test tests/libraries/timewarp-identity-tests/entra-tenant-resolver-tests.cs` with the version-aware fake. The issuer tests passed. The v1 request produced `UnexpectedIssuer`, failing `Success_Should_Parse_The_Issuer_Guid`, `Found_Result_Should_Be_Served_From_Cache` and `Cache_Should_Accept_A_Size_Limit`.
- Manual lookup on 2026-12-28 with `curl -fsS https://login.microsoftonline.com/contoso.com/v2.0/.well-known/openid-configuration` returned HTTP 200 and issuer `https://login.microsoftonline.com/6babcaad-604b-40ac-a9d7-9fd97c0b779f/v2.0`.

## Results

Entra domain lookup now requests the v2 discovery document so the existing strict issuer parser can extract the tenant ID. The resolver design and identity overview document the corrected address. Offline tests return the issuer matching each discovery path and verify that the parser rejects v1 issuers.

### How to validate

- Smoke — On Admin → Authentication, look up `contoso.com`.
- Expect — The tenant ID is `6babcaad-604b-40ac-a9d7-9fd97c0b779f` and no unexpected issuer error appears.
- `./bin/dev build` passed with zero errors and zero warnings.
- `./bin/dev test tests/libraries/timewarp-identity-tests/entra-tenant-resolver-tests.cs` passed both issuer and lookup classes through the project runner. This file has no standalone runfile guard.
- `ganda repo audit --fix` passed 50 checks with zero failures and four warnings (build-settings, gitignore-scope, workflow-settings, written-paths).

### Review disposition

- Round 1, effort 1, roster `general`: 0 findings (bug 0, suggestion 0, nit 0).
- Disposition: `clean`. No wontfix and no escalation.
- The implementer restatement matches the task; no misread.
- Trail: `review/review-framework.md` and `review/round-1/`.
