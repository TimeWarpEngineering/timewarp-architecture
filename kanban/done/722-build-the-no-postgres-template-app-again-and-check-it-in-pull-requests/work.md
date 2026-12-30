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

- Fix pass 2 addressed M1 by correcting the shipped feature placement guide and linking the variant list. M2 timing and the sequential build decision are below.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-30T16:05:21Z

### Regression proof

- Before changing the web server, the original `time ./bin/dev template-smoke` on the master tree (dee71d192) passed in 12m07s with SmokeDefault alone.
- After installing the expanded gate with `dotnet run --file tools/dev-cli/dev.cs -- self-install`, ran `time ./bin/dev template-smoke` with master's original import still inside the postgres guard. SmokeDefault passed. SmokeNoPostgres failed in directory-endpoints.cs(7,94) with CS0246 for IDirectoryOperations. The PR command exited 1 in 12m15s.

### Timing and runtime checks

The original local runs took 12m07s before and 11m49s after. The first populated caches, so their difference cannot isolate the added cost.

For the CI baseline, `gh run view <id> --json jobs` gave these successful PR job durations before the change, in seconds.

| Run | template-smoke | ci (integration) |
| --- | ---: | ---: |
| [52735242757](https://github.com/TimeWarpEngineering/timewarp-architecture/actions/runs/52735242757) | 658 | 665 |
| [52713316509](https://github.com/TimeWarpEngineering/timewarp-architecture/actions/runs/52713316509) | 543 | 669 |
| [52673147684](https://github.com/TimeWarpEngineering/timewarp-architecture/actions/runs/52673147684) | 621 | 649 |
| [52586343821](https://github.com/TimeWarpEngineering/timewarp-architecture/actions/runs/52586343821) | 609 | 429 |
| Median | 615 | 657 |

For M2, a warm local run of `./bin/dev template-smoke` took 1,026.019 seconds. I timestamped each output line with Python's `time.monotonic()` from process launch. The last SmokeDefault aggregator finished and `Generate SmokeNoPostgres` began at 892.538 seconds. `SmokeNoPostgres OK` appeared at 1,025.985 seconds. Generation, checks, restore and build therefore added 133.447 seconds (2m13s), including 89.83 seconds of compilation. The rest of the command took 892.572 seconds (14m53s). Both apps shared the pack, install and package folder.

Keep the builds sequential. Adding the measured local cost to the median smoke job gives about 748 seconds, 91 seconds longer than median integration. That gap is below the task's threshold of several minutes. This extrapolation assumes the runner adds the same time as the workstation. Check the PR's two job durations once CI runs to confirm the gap.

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

### Fix pass 2 validation

- `./bin/dev build` passed with zero errors and warnings. No test file changed or was named in the findings.
- Smoke with `./bin/dev template-smoke` and timestamp the output lines. Expect all three SmokeDefault tiers and a clean SmokeNoPostgres build. Passed in 17m06s with 15 standalone and 740 aggregator tests passing and both solutions at zero warnings and errors.
- `mise exec node@26.15.0 -- ./bin/dev lint-skills` passed for the shipped guide and the rest of the skill and eval files.
- `ganda repo audit --fix` passed with 49 checks passing, zero failures and five warnings reported. It made no changes.

### Review disposition

Two rounds at effort 1 with the general reviewer (reviewer-claude). Disposition is clean. Both suggestions, M1 (stale smoke coverage in the feature placement guide) and M2 (unusable timing record), are fixed. Nothing is open or wontfix. The rounds are under `review/round-1/` and `review/round-2/`.

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
