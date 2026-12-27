## Session

- 2026-12-27, Codex implementer, uncapped. Read RR-tests-02 in task 663.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T17:21:53Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session a5c4f2a0-9444-4d1c-9087-5ca8014b533d, max-turns 200, artifacts verdict.json — 2026-12-27T17:24:16Z

## Goal (implementer restatement)

Make database tests fail clearly when Docker is not running
- When Postgres is not available, every test that needs it fails, on a developer machine as in CI.
- The message says to start Docker or to set `PostgresDbOptions__ConnectionString` or `ConnectionStrings__postgres-db`. It covers `DockerUnavailableException`.
- Put this in `PostgresTestAvailability`, so no caller decides for itself. Delete the `[SKIP]` branches, the `ShouldSkip` hooks and the CI-only branches they make unnecessary.
- Tests that do not need a database still pass without Docker.
- Keep the second container start attempt.
- Move the failure into the shared helper and delete the skip paths.
- Test the helper's message for an unavailable Docker without stopping the machine's Docker.
- Run the affected suites once with an unreachable Docker endpoint, and record that they fail and name the cause.
- Run them with Docker and record that they pass.
- `dev build` has 0 warnings and 0 errors, the affected suites pass, and `ganda repo audit` passes.

## Results

Database tests now fail locally and in CI when Testcontainers cannot supply Postgres. The shared helper tells developers to start Docker or set either connection string and retains the original exception. The existing second start attempt and host port probe remain in place. Removing early returns from the EF contracts, persistence tests and web hosts prevents Jaribu from reporting unexecuted assertions as passes.

### How to validate

- Build with `./bin/dev build`. Passed with 0 errors and 0 warnings.
- Smoke with both connection variables unset. Use the 15 paths below as `files` in one Bash array. Run `bwrap --dev-bind / / --ro-bind /dev/null /run/docker.sock --setenv DOCKER_HOST tcp://127.0.0.1:1 ./bin/dev test --no-build "${files[@]}"` on Linux. The private mount hides Testcontainers' Unix socket fallback only in the test process. Docker stayed running.
- Expect exit 1. Observed 105 failures across 28 classes. All 105 reported “Postgres is unavailable. Start Docker or set PostgresDbOptions__ConnectionString or ConnectionStrings__postgres-db.” along with the Docker endpoint failure. The agent link model and Docker guidance classes passed.
- Smoke with Docker running using `./bin/dev test --no-build "${files[@]}"`. Expect the same selection to pass. All 30 class runs passed in one invocation. These are project tests without standalone `#if !JARIBU_MULTI` entry points.

- `tests/container-apps/web/web-infrastructure-tests/account-merge-tests.cs` passed.
- `tests/container-apps/web/web-infrastructure-tests/agent-human-link-open-index-tests.cs` passed.
- `tests/container-apps/web/web-infrastructure-tests/ef-payment-state-tests.cs` passed.
- `tests/container-apps/web/web-infrastructure-tests/ef-pending-migrations-probe-tests.cs` passed.
- `tests/container-apps/web/web-infrastructure-tests/ef-principal-role-store-tests.cs` passed.
- `tests/container-apps/web/web-infrastructure-tests/ef-principal-store-contract-tests.cs` passed.
- `tests/container-apps/web/web-infrastructure-tests/ef-role-store-tests.cs` passed.
- `tests/container-apps/web/web-infrastructure-tests/ef-site-settings-store-tests.cs` passed.
- `tests/container-apps/web/web-infrastructure-tests/feedback-postgres-persistence-tests.cs` passed.
- `tests/container-apps/web/web-infrastructure-tests/postgres-connection-recovery-tests.cs` passed.
- `tests/container-apps/web/web-infrastructure-tests/profile-postgres-persistence-tests.cs` passed.
- `tests/container-apps/web/web-server-integration-tests/features/agent-chat/chat-target-admin-tests.cs` passed.
- `tests/container-apps/web/web-server-integration-tests/features/data-protection/data-protection-key-ring-tests.cs` passed.
- `tests/container-apps/web/web-server-integration-tests/features/settings/site-settings-boot-pending-migrations-tests.cs` passed.
- `tests/container-apps/web/web-infrastructure-tests/postgres-test-availability-tests.cs` passed.

The following support files have no standalone runfile entry point. The EF fixture above exercised the shared principal cases. CI covers the remaining host and feedback consumers.

- `source/container-apps/web/features/feedback/feedback-postgres-stores-tests.cs` is shared support.
- `tests/common/timewarp-testing/postgres-test-availability.cs` is shared support.
- `tests/common/timewarp-testing/postgres-web-host.cs` is shared support.
- `tests/common/timewarp-testing/principal-store-contract-tests/add-persists-version-as-is.cs` is shared support.
- `tests/common/timewarp-testing/principal-store-contract-tests/attach-bumps-principal-version.cs` is shared support.
- `tests/common/timewarp-testing/principal-store-contract-tests/caller-ahead-conflict.cs` is shared support.
- `tests/common/timewarp-testing/principal-store-contract-tests/caller-instance-not-advanced.cs` is shared support.
- `tests/common/timewarp-testing/principal-store-contract-tests/credentials.cs` is shared support.
- `tests/common/timewarp-testing/principal-store-contract-tests/merge.cs` is shared support.
- `tests/common/timewarp-testing/principal-store-contract-tests/principals.cs` is shared support.
- `tests/common/timewarp-testing/principal-store-contract-tests/quarantine-loss-race.cs` is shared support.
- `tests/common/timewarp-testing/principal-store-contract-tests/revoke-resurrection-race.cs` is shared support.
- `tests/common/timewarp-testing/principal-store-contract-tests/snapshot-semantics.cs` is shared support.
- `tests/common/timewarp-testing/principal-store-contract-tests/stale-principal-update.cs` is shared support.
- `tests/common/timewarp-testing/principal-store-contract-tests/tier-demotion-race.cs` is shared support.

- `ganda repo audit --fix` passed with 50 checks passed, 0 failed and one written-paths warning for 42 unmatched paths.

### Review disposition

- Round 1, effort 3, roster `general`, on `bb7474222141f16f38e75531b7d9f70b5b49946e`.
- Findings: 0 bugs, 0 suggestions, 0 nits. Disposition: `clean`.
- The goal restatement matches the task. No misread.
- The recorded 105 failures equal the number of database test methods in the 14 affected test files, counted by reading them.
- Files: `review/review-framework.md`, `review/round-1/`.

## Review

- Round 1: Done
