# Report unlisted projects from Muundo conformance

## Description

Task 589 pinned `TimeWarp.Muundo.Conformance` 1.0.0-beta.3, the version that existed when
its walk started. Two releases followed on 2026-12-09, both on the org GitHub Packages
feed. `1.0.0-beta.5` is the newest.

- `1.0.0-beta.4` (timewarp-muundo 010) adds one thing this repo wants: when the check reads
  a `.slnx`, it reports each `*.csproj` on disk that the solution does not name, so a
  project left out of `timewarp-architecture.slnx` no longer goes unchecked without notice.
  It also accepts a `.sln`, a `.csproj`, or a directory with no solution. Existing `.slnx`
  calls are unchanged.
- `1.0.0-beta.5` (timewarp-muundo 011) moves `TimeWarp.Muundo.Pele` to `TimeWarp.Pele`
  1.0.0-beta.6. The conformance package is otherwise the same as beta.4.

## Depends on

- 589

## Requirements

- The pin is already done: 589 (commit `a45f96e19`) pinned `TimeWarp.Muundo.Conformance`
  1.0.0-beta.6 from nuget.org. Do not change the pin unless a newer prerelease is needed for
  the unlisted-projects rule below.
- Run the conformance test and read `ConformanceCheckResult.UnlistedProjects`. List in
  Notes every project it reports. `timewarp-templates/` has its own solution and is
  expected to appear.
- Decide per reported project: add it to `timewarp-architecture.slnx`, or leave it out
  because it belongs to another solution or is a fixture. Record each decision in Notes.
- If every remaining unlisted project can be excluded by a rule the check supports, set
  `ConformanceCheckOptions.UnlistedProjectsAreErrors` so a new stray project fails the
  test. If the check has no way to exclude a known directory such as
  `timewarp-templates/`, leave it a warning and write that gap in Notes as a
  timewarp-muundo follow-up. Do not work around it.
- The repo's build, test, and `ganda repo audit` pass.

## Goal (implementer restatement)

The architecture conformance test reads `timewarp-architecture.slnx` with Muundo 1.0.0-beta.6,
which now reports every `*.csproj` on disk that the solution does not list
(`ConformanceCheckResult.UnlistedProjects`). Make that report visible in the test output, list
each reported project in Notes with a keep-out or add-to-slnx decision, and then either turn the
report into an error (`UnlistedProjectsAreErrors`) when every remaining project can be excluded by
a rule Muundo supports, or leave it a warning and record the missing exclusion rule as a
timewarp-muundo follow-up. No workaround for a missing Muundo rule.

Acceptance:

- Notes list every unlisted project the check reports, each with a decision.
- `UnlistedProjectsAreErrors` is set, or the Muundo gap is written in Notes.
- The pin stays at 1.0.0-beta.6 unless a newer prerelease is needed.
- `dev build` passes and the conformance test passes.

## Checklist

- [x] Unlisted projects listed in Notes with a decision each
- [x] `UnlistedProjectsAreErrors` set, or the Muundo gap recorded
- [ ] PR open, CI green

## Results

The architecture conformance test now prints Muundo's unlisted-project report: the summary line
counts unlisted projects, and each one prints as a `warning:` line. The check reports five
`*.csproj` files that `timewarp-architecture.slnx` does not list (the templates project, an eval
fixture, the two Jaribu family aggregators, and timewarp-testing-tests). Each is out of the
solution on purpose, and the decisions are in Notes. Muundo 1.0.0-beta.6 has no option to exclude
a known directory, so `UnlistedProjectsAreErrors` stays off and the test's Design region records
why. The missing exclusion option is written in Notes as a timewarp-muundo follow-up. The
`TimeWarp.Muundo.Conformance` pin stays at 1.0.0-beta.6.

Gates:

- `./bin/dev build`: PASS, 0 errors, 0 warnings.
- `./bin/dev test --no-build tests/architecture/architecture-conformance-tests/architecture-conformance-tests.cs`:
  PASS, `Model_Given_` 3 passed, `Solution_Given_` 1 passed (conformance check 150.8s, 0 refused,
  776 unclaimed names, 5 unlisted projects, all warnings).
- `./bin/dev deps check`: not run, no package reference changed.

### How to validate

Smoke: `./bin/dev build`, then
`./bin/dev test -v tests/architecture/architecture-conformance-tests/architecture-conformance-tests.cs`.

Expect: both test classes pass. The `Solution_Given_` output has
`Conformance check: …, 0 refused, … unclaimed names (warnings), 5 unlisted projects (warnings).`
followed by five `warning: Unlisted project '…' is not in timewarp-architecture.slnx` lines for
`evals/contracts/fixtures/web-contracts.csproj`,
`tests/common/timewarp-testing-tests/timewarp-testing-tests.csproj`,
`tests/container-apps/api/api-jaribu-tests/api-jaribu-tests.csproj`,
`tests/container-apps/web/web-jaribu-tests/web-jaribu-tests.csproj`, and
`timewarp-templates/source/timewarp-architecture-template/timewarp-architecture-template.csproj`.

Review round 1 (2026-12-10): effort 2, roster general. Counts: bug 0, suggestion 0, nit 0, all statuses 0. Disposition: clean. Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Review

- Round 1: Done

## Notes

- Why: Steve 2026-12-09 asked for 589 to pin beta.4. The 589 walk was already past
  implement with beta.3 pinned, so the bump is this task.
- Target moved to beta.5 on 2026-12-09 (Steve "update it"), after timewarp-muundo 011
  released it.

- Groom 2026-12-09: 589 shipped the pin at beta.6, so this task is only the unlisted-projects
  report. why: groom 2026-12-09

- Unlisted projects (2026-12-10, `Solution_Given_.Check_Should_FindNoRefusedEdge` on 1.0.0-beta.6,
  5 reported, all warnings). Decision for each: leave it out of `timewarp-architecture.slnx`.
  - `timewarp-templates/source/timewarp-architecture-template/timewarp-architecture-template.csproj`:
    belongs to `timewarp-templates/timewarp-templates.slnx`. Expected.
  - `evals/contracts/fixtures/web-contracts.csproj`: eval fixture with deliberately bad code
    (`bad-nullability-command.cs`). It also shares the file name `web-contracts.csproj` with the
    real web contracts project, which Muundo refuses (two projects with one file name).
  - `tests/container-apps/api/api-jaribu-tests/api-jaribu-tests.csproj` and
    `tests/container-apps/web/web-jaribu-tests/web-jaribu-tests.csproj`: JARIBU_MULTI family
    aggregators (task 136). Their csproj says "Not in the .slnx"; `dev build` and `dev test` build
    and run them by glob.
  - `tests/common/timewarp-testing-tests/timewarp-testing-tests.csproj`: suite-shaped aggregator
    for timewarp-testing's own infra (task 145-002), kept out like the family aggregators
    (task 210 review confirmed). `dev build` builds it outside the solution.
- `UnlistedProjectsAreErrors` stays off. Muundo 1.0.0-beta.6 (`ProjectDiscovery`) skips only
  `.gitignore` matches, dot directories, `bin`, and `obj`; `ConformanceCheckOptions` has no way to
  exclude a known directory or project. Ignoring these paths in `.gitignore` would untrack them,
  so that is not an option.
- timewarp-muundo follow-up (not filed from this walk): add an exclusion option to
  `ConformanceCheckOptions` (for example `ExcludedProjectPaths` or excluded directory globs relative
  to the solution directory) so a consumer can name known out-of-solution projects and set
  `UnlistedProjectsAreErrors`. Then this repo excludes the five paths above and turns the warning
  into an error.

## Session

- Created: b1db3890-f0c7-446c-8e70-d40ea6d46ad0 (2026-12-09)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 5a932cd5-5056-487c-a57c-5a116104104f, max-turns 500, Done — 2026-12-10T05:40:56Z
- Review oracle: grok (xAI, Grok 4.7), effort 2, roster general, round 1, clean — 2026-12-10
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a25e78-1d0a-7013-b203-c2282a4aef58, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-10T05:47:00Z

## Learnings

- Misread: the Goal restatement's acceptance says `dev build` and the conformance test pass. The Requirements also say the repo's test run and `ganda repo audit` pass. Results follow the restatement and record `./bin/dev build` plus the conformance file. That run covers this diff. Audit stays with the host audit node. Not filed as a finding.
- Misread: the Requirements allow leaving a project out when it belongs to another solution or is a fixture. The restatement says a keep-out or add-to-slnx decision, with no limit on the reason. Three of the five (`api-jaribu-tests`, `web-jaribu-tests`, `timewarp-testing-tests`) are neither another solution nor a fixture. Their csproj comments and tasks 136, 145-002, and 210 already keep them out of `timewarp-architecture.slnx`. The recorded keep-out matches that, so this was not filed as a finding.

## Parked

2026-12-10 at merge: PR #786 CI is red; refusing merge. check 'ci (publish)' (run 48482325298) concluded failure.

No failing command output.
