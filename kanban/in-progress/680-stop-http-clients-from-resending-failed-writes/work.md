## Session

- Implementation by Codex (2026-12-27, uncapped)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T15:54:15Z
- Review round 1: general axis, effort 1 (Claude Opus 5.6, 2026-12-27)
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 8e9afd2e-ceb6-420b-9e82-75d594b3559e, max-turns 80, artifacts verdict.json — 2026-12-27T15:56:21Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T16:05:39Z
- Review round 2: general axis, effort 1 (Claude Opus 5.6, 2026-12-27)

## Goal (implementer restatement)

- Stop HTTP clients from resending failed writes.
- Configure the standard handler with `options.Retry.DisableForUnsafeHttpMethods()`. Suppress `EXTEXP0001` at that call only.
- GET and other safe requests keep their retries.
- Keep the chat and Entra clients' removal of the handler (`source/container-apps/web/features/agent-chat/chat-target-outbound-server.cs:89`, `source/libraries/timewarp-identity/settings/entra-tenant-resolver.cs:246`). They need it because of the attempt timeout, not only the retries.
- State in the Design region why writes are not retried.
- Turn off retries for unsafe methods in the service defaults.
- Test a client built through `AddServiceDefaults`: a POST answered with 500 is sent once, and a GET answered with 500 is still retried.
- `dev build` has 0 warnings and 0 errors, the affected suites pass, and `ganda repo audit` passes.
- The suppression must pass `dev check-analyzer-exceptions`. This code ships in generated apps, so run `dev template-smoke`.

## Review

- Round 1: Blocked — open M1
- Fix pass 2 addressed M1 by validating the generated app with web disabled. No source changes were needed.
- Round 2: Done
## Notes

- Read RR-hosts-01 in task 663 under in-progress. The web server's self-call client inherits the shared handler. Chat and Entra still remove it to avoid the attempt timeout.
- Scoped EXTEXP0001 to the experimental call and recorded one exception in the shipped inventory and audit baseline. The first build caught TWA0023 on the options parameter. Naming it httpStandardResilienceOptions fixed the diagnostic.

## Results

Server HTTP clients using AddServiceDefaults now stop after a failed write, even when the server may have committed it before returning an error. Safe requests retain standard retries. A factory-client regression test counts sends through a simulated HTTP 500 followed by success.

### How to validate

- Smoke with `./bin/dev test tests/container-apps/aspire/aspire-tests/service-defaults-http-resilience-tests.cs`. Both cases passed again in the Aspire project on fix pass 2 (Jaribu project test, no standalone runfile). Expect POST to return 500 after one send and GET to return 200 after two sends.
- `./bin/dev build` passed with 0 warnings and 0 errors.
- `./bin/dev check-analyzer-exceptions` passed with 661 obligations.
- `./bin/dev check-version` passed for 2.0.0-beta.47.
- `./bin/dev template-smoke` passed for the default app. Verified the generated filter and inventory entry.
- `./bin/dev template-smoke --variant SmokeNoWeb` passed (M1). Expect the generated `aspire-tests` project to compile with `--web false`. The Release build had 0 warnings and 0 errors. The generated `global-usings.cs` retained Microsoft.Extensions.DependencyInjection and System.Net. This file has no standalone tests. The generated CLI build, 5 standalone tests and 14 API tests passed.
- `ganda repo audit --fix` passed again on fix pass 2 (49 passed, 0 failed, 2 warnings reported). The report notes task 679 in a separate live walk and 42 unmatched written paths.

### Review

- Round 1 (general, effort 1): 1 bug open, 0 fixed, 0 wontfix. M1: the change edits an `#if(web)` region, and no web-off template smoke is recorded. Fix pass 2 supplied the missing evidence above. Findings are in `review/round-1/`.
- Round 2 (general, effort 1): 0 open, 1 fixed (M1, bug), 0 wontfix. The fix delta is the web-off smoke record in this file; no product file changed since round 1. Findings are in `review/round-2/`.
- Disposition: clean after 2 rounds.
