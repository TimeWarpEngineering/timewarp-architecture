# Make database tests fail clearly when Docker is not running

## Description

Database tests that cannot reach Postgres return early on a developer machine, and the runner counts them as passed. When Docker is stopped completely, the same tests fail with an unclear error instead. A green local run therefore does not prove that the database code was tested.

Findings: RR-tests-02, from the repository review in task 663 (candidate T1).

## Propagation

likely

## Evidence

The cited code was read on master at `201bac505` (2026-12-25), and the problem is still there.

- `tests/common/timewarp-testing/postgres-test-availability.cs:77-82` turns five exception types into a skip reason. `DockerUnavailableException` is not one of them, so it escapes.
- Callers print `[SKIP]` and return, for example `tests/container-apps/web/web-infrastructure-tests/ef-principal-store-contract-tests.cs:29-37`. `git grep -n '\[SKIP\]' -- tests source` lists the rest, in the web infrastructure and web server integration suites.
- The shared cases in `tests/common/timewarp-testing/principal-store-contract-tests/` have a `ShouldSkip` hook for the same purpose.
- Jaribu records a skip only when it is decided before the test runs, so a skip decided inside a test always counts as passed.

Read first: `kanban/to-do/663-repository-review-of-timewarp-architecture/repo-review/challenge/round-1/rr-tests-02.md`. Each gives the full reasoning and the counterexamples already ruled out.

## Requirements

- When Postgres is not available, every test that needs it fails, on a developer machine as in CI.
- The message says to start Docker or to set `PostgresDbOptions__ConnectionString` or `ConnectionStrings__postgres-db`. It covers `DockerUnavailableException`.
- Put this in `PostgresTestAvailability`, so no caller decides for itself. Delete the `[SKIP]` branches, the `ShouldSkip` hooks and the CI-only branches they make unnecessary.
- Tests that do not need a database still pass without Docker.
- Keep the second container start attempt.

## Checklist

- [ ] Move the failure into the shared helper and delete the skip paths.
- [ ] Test the helper's message for an unavailable Docker without stopping the machine's Docker.
- [ ] Run the affected suites once with an unreachable Docker endpoint, and record that they fail and name the cause.
- [ ] Run them with Docker and record that they pass.
- [ ] `dev build` has 0 warnings and 0 errors, the affected suites pass, and `ganda repo audit` passes.

## Notes

To simulate a missing Docker, point `DOCKER_HOST` at an unused address for that one process. Do not stop the Docker service, because other work on the machine uses it.

## Session

- Created: 3383917 (2026-12-25)
