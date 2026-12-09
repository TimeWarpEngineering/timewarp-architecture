# Move the Muundo conformance pin to 1.0.0-beta.4 and report unlisted projects

## Description

Task 589 pinned `TimeWarp.Muundo.Conformance` 1.0.0-beta.3, the version that existed when
its walk started. `1.0.0-beta.4` was released on 2026-12-09 to the org GitHub Packages feed
(timewarp-muundo 010). It adds one thing this repo wants: when the check reads a `.slnx`,
it reports each `*.csproj` on disk that the solution does not name, so a project left out
of `timewarp-architecture.slnx` no longer goes unchecked without notice.

beta.4 also accepts a `.sln`, a `.csproj`, or a directory with no solution. Existing
`.slnx` calls are unchanged.

## Depends on

- 589

## Requirements

- Move the `TimeWarp.Muundo.Conformance` pin in `Directory.Packages.props` to
  1.0.0-beta.4, plus any other Muundo id 589 pinned beside it.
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

## Checklist

- [ ] Pin at 1.0.0-beta.4
- [ ] Unlisted projects listed in Notes with a decision each
- [ ] `UnlistedProjectsAreErrors` set, or the Muundo gap recorded
- [ ] PR open, CI green

## Notes

- Why: Steve 2026-12-09 asked for 589 to pin beta.4. The 589 walk was already past
  implement with beta.3 pinned, so the bump is this task.

## Session

- Created: b1db3890-f0c7-446c-8e70-d40ea6d46ad0 (2026-12-09)
