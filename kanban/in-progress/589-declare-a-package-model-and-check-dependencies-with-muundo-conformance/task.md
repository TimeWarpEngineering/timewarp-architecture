# Declare a package model and check dependencies with Muundo conformance

## Description

Make dependencies in this repo flow the way the architecture says they should, and fail a
test when they do not.

Two libraries do this together:

- `TimeWarp.Ramani.Packages` (timewarp-ramani 038) is a UML package model. The repo states
  which dependencies are allowed: `PackageModel.Named(...).Package(...).BoundTo(...)
  .Depends(...)`, `IsolateChildren`, and merge for source-only packages.
- `TimeWarp.Muundo` (Swahili for "structure") reads what the code really references.
  `TimeWarp.Muundo.Conformance` joins the two:
  `SolutionConformance.Check(model, "timewarp-architecture.slnx").ThrowIfFailed()`. A
  refused edge names the two packages, the rule, and the file and line.

Muundo was built for this and has had no consumer until now. `1.0.0-beta.3` is its first
published version, on the org GitHub Packages feed
(`https://nuget.pkg.github.com/TimeWarpEngineering/index.json`), released 2026-12-09. Its
readme in timewarp-muundo shows each call.

This repo already enforces slice isolation with the TWA0009 analyzer. This task adds the
layer and project direction rules a per-file analyzer does not see, and finds out how the
two fit together.

## Requirements

- Pin `TimeWarp.Muundo.Conformance` 1.0.0-beta.3 (it brings `TimeWarp.Muundo`,
  `TimeWarp.Muundo.Roslyn`, and `TimeWarp.Ramani.Packages`) in a test project only. Product
  projects do not reference it. Add the GitHub Packages source and its source mapping if
  this repo does not already restore from that feed, and give CI the restore credential
  (`packages: read`).
- Declare one package model for `timewarp-architecture.slnx` in that test project. Derive
  the allowed directions from what the repo already documents (the solution folders
  `foundation`, `libraries`, `analyzers`, `container-apps`; the slice rules behind TWA0009;
  the architecture docs). Do not invent rules the docs do not state. Where the docs are
  silent, write the question in Notes for Steve and leave that edge allowed.
- Start at project level (assembly names). Add namespace-level rules only where a documented
  rule is about namespaces, such as slices inside one project.
- One test runs the check on this solution. It passes on master. Every edge the code has
  today that the documented rules refuse is either fixed here when the fix is small, or
  listed in Notes with file and line and allowed in the model with a comment naming the
  follow-up. Do not hide a violation by leaving its package out of the model.
- Record in Notes: how long the check takes (the namespace reader compiles the solution),
  whether it fits the normal test run or needs its own, and what TWA0009 already covers so
  the model does not restate it.
- Record in Notes what was awkward or missing in Muundo or Ramani.Packages. Those become
  tasks in timewarp-muundo or timewarp-ramani; do not work around a defect silently.
- `timewarp-templates/timewarp-templates.slnx` is out of scope.
- The repo's build, test, and `ganda repo audit` pass.

## Checklist

- [ ] Conformance package pinned in a test project; restore works locally and in CI
- [ ] Package model declared from documented rules; open questions in Notes
- [ ] Conformance test passes on this solution
- [ ] Existing violations fixed or listed with a follow-up
- [ ] Run time and TWA0009 overlap recorded
- [ ] Muundo and Ramani friction recorded
- [ ] PR open, CI green

## Notes

- Why: Steve 2026-12-09, "I am sure we intended to use it in timewarp-architecture. To
  ensure dependencies flow properly."
- timewarp-muundo 010 lets the check run from a csproj or a directory with no `.slnx`. This
  repo has a `.slnx`, so this task does not wait on it.

## Session

- Created: b1db3890-f0c7-446c-8e70-d40ea6d46ad0 (2026-12-09)
