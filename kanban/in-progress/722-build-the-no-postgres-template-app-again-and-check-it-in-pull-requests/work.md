## Goal (implementer restatement)

Build the no-Postgres template app again and check it in pull requests

- An app generated with `--postgres false` builds with zero warnings and errors, and its own tests pass. Look for further errors behind this one: the compiler stopped at the first.
- In that app the directory sync page and its endpoints resolve their services at run time. The in-memory path in `directory-store.cs` is what they use there.
- Fix the cause where it is: usings that every app needs stand outside the `postgres` block. Do not exclude directory sync from the no-Postgres app and do not add a second using at the file.
- Every pull request and master push that runs `template-smoke` also generates and builds `SmokeNoPostgres`. A mistake like this one must fail the pull request, before a release.
- Keep the added time small. Template smoke takes about 11 minutes today, about as long as `ci (integration)`. Pack once and reuse the packages and the restored package folder. Measure the job before and after, and record both in `work.md`. When it becomes the slowest job by more than a few minutes, run the two builds side by side if the runner has the memory for it.
- The nightly matrix keeps every variant and its app tests.
- Update the comments that say pull requests run `SmokeDefault` alone (`workflow.yml`, `workflow-command.cs`, `template-smoke-matrix.cs`, and any guide that repeats it).

### Checklist

- The failure is reproduced from the current master before the fix, with the command in `work.md`
- `--postgres false` app builds and its tests pass
- Directory sync services resolve in that app
- Pull request template smoke covers `SmokeNoPostgres`; shown to fail when the using is put back
- Job time before and after recorded
- Comments and guides agree with what runs

### Out of scope

- Cutting a release. The fix ships with the next one.
- Adding the other flag-off variants to pull requests.

## Session

Implementation under ganda task work 722. The claim tree matches origin/master at dee71d192.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-30T15:40:11Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 6abb6987-01f9-49b0-8e2d-1f9640364e4e, max-turns 80, artifacts verdict.json — 2026-12-30T15:42:50Z

### Regression proof

- Before changing the web server, the original `time ./bin/dev template-smoke` on the master tree (dee71d192) passed in 12m07s with SmokeDefault alone.
- After installing the expanded gate with `dotnet run --file tools/dev-cli/dev.cs -- self-install`, ran `time ./bin/dev template-smoke` with master's original import still inside the postgres guard. SmokeDefault passed. SmokeNoPostgres failed in directory-endpoints.cs(7,94) with CS0246 for IDirectoryOperations. The PR command exited 1 in 12m15s.

### Timing and runtime checks

The local PR command took 12m07s before and 11m49s after. These are elapsed times for the smoke step on this workstation. The first run also populated caches, so the difference does not establish a speedup. The two builds stay sequential. They share the existing pack, install and NuGet package folder. SmokeDefault keeps the generated CLI and Jaribu checks. SmokeNoPostgres stops after the Release solution build on PRs and pushes. Explicit variant, matrix and app-test runs retain their full checks.

The configured authentication browser test visited /admin/directory-sync twice and saw “No runs yet” from the real read endpoint. Only the subsequent preview response was mocked. The generated DirectoryStore reads DirectoryMemory.Snapshots. The unconfigured site-map host correctly omits this destination. Its old expectation included every registered route regardless of availability.

## Results

Move the directory-sync application import outside the Postgres guard so the server can register and resolve directory operations with its in-memory store. Build SmokeNoPostgres alongside SmokeDefault in the PR and push smoke job. Keep all eight nightly variants and their app tests. Correct the site-map browser test for a host without Microsoft 365 configuration and update the CLI help and guides.

### How to validate

- Smoke with `./bin/dev build`. Expect a clean Release build. Passed with zero warnings and errors.
- `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/site-map-playwright-tests.cs` passed 1/1. This project test has no standalone JARIBU_MULTI guard. The CLI selected its class.
- `./bin/dev template-smoke` passed in 11m49s. Expect both generated solutions to build with zero warnings and errors and the shared package folder to be cleaned of smoke entries.
- `./bin/dev template-smoke --variant SmokeNoPostgres --app-tests` built cleanly. All three standalone checks, 643 aggregator tests and seven of eight additional projects passed. The initial browser run exposed the stale site-map assertion. After its correction the site map passed, but Chromium reported ERR_NETWORK_CHANGED in the breadcrumb test and the profile redaction test saw a stale display name.
- From the same generated app's tests/container-apps/web/web-spa-playwright-tests directory, `TIMEWARP_TEST_PORT_BASE=30500 ./bin/Release/net11.0/web-spa-playwright-tests` passed all 61 tests with zero skips on the unchanged binary. Expect directory sync to load for the configured administrator and stay hidden on the unconfigured host.
- `./bin/dev template-smoke --matrix` passed all eight variants in 65m40s, including the generated CLI, standalone and aggregator checks for SmokeNoPostgres. Each app received 11 literal beta.52 pins.
- `mise exec node@26.15.0 -- ./bin/dev lint-skills` passed all 17 skills and both eval files with the pinned vally 0.19.0. The default Node installation lacked vally.
- `./bin/dev check-version` found beta.51 already published. After the audit updated source/Directory.Build.props, beta.52 passed for all 12 packages. No release was cut.
- `ganda repo audit --fix` passed 50 checks with zero failures. The four warnings were build-settings, gitignore-scope, workflow-settings and written-paths.

## Review

- Round 1: Blocked — open M1, M2
