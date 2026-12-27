# Run the two tests that never run and give test hosts the app's own settings

## Description

Two sign-in tests never run. They are declared in a form the test runner skips without a warning. Separately, a shared test host can load another server's settings file last, so a test may run with settings that the real app does not use.

Findings: RR-tests-01, RR-tests-03, from the repository review in task 663.

## Propagation

likely

## Evidence

The cited code was read on master on 2026-12-25. Nothing has been reproduced by running it.

- `Registration_Should_MatchTheSeedAndTheAgentTokenScheme` (`open-api-bearer-security-tests.cs:112`) and `Registration_Should_Match_The_Identity_Session_Scheme` (`open-api-operation-security-tests.cs:183`) return `void`. Jaribu runs only methods that return `Task`. Both files are in `tests/container-apps/web/web-server-integration-tests/`.
- `web-application-host.cs:75-84` adds the `appsettings.json` from the test output last. That file can belong to another referenced server, and it overrides the hosted server's development settings and environment variables. Which server's file wins, and which tests it affects, is not established.

Read first, in `kanban/in-progress/663-repository-review-of-timewarp-architecture/repo-review/challenge/round-1/`: `rr-tests-01.md`, `rr-tests-03.md`. They correct the original claims and list the counterexamples already ruled out.

## Requirements

- Start by reproducing each finding with a failing test. If one does not reproduce, record why and change nothing for it.
- Both tests run and pass.
- A test method that would be skipped for its return type is reported. The check belongs in Jaribu. If it needs a Jaribu change, describe it in the results for a separate task there, and do not build a second check here.
- A test host uses the hosted server's own settings. A test that needs an override gives it its own file name, and it loads before environment variables.
- Keep the metered capability's `PostConfigure` in the tests until a test shows that it is not needed.

## Checklist

- [ ] Reproduce each finding and record the result.
- [ ] Return `Task` from both tests and show that they appear in the run.
- [ ] Test: start the web server without an override and expect the values from its `appsettings.Development.json`.
- [ ] Run every suite that uses the shared host, and record any test that only passed because of the wrong settings.
- [ ] `dev build` has 0 warnings and 0 errors, the affected suites pass, and `ganda repo audit` passes.

## Notes

- 685 changes how the same suites behave without Docker. The two tasks do not depend on each other.

## Session

- Created: fdc653bf-ebac-493e-9e49-98a6d18b882b (2026-12-25)
