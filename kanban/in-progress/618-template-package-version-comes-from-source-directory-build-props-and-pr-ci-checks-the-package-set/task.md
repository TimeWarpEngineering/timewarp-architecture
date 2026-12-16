# Template package version comes from source Directory.Build.props and PR CI checks the package set

## Description

Master CI has been red since the 614 merge, and the beta.39 release is blocked on it.

The repo states the package version twice:

- `source/Directory.Build.props` `<Version>` (every library package)
- `timewarp-templates/Directory.Build.props` `<Version>` (the `TimeWarp.Architecture` template
  package). Its comment says "Keep in sync".

Every bump through beta.38 edited both by hand. In 614's walk, the `ganda repo audit --fix`
`released-version` fix (commit `be6b000dc`) bumped `source/` to 2.0.0-beta.39 and left the
template at 2.0.0-beta.38. Master's `pack-only` then failed every push since:

```
Missing package(s): TimeWarp.Architecture.2.0.0-beta.39.nupkg
Unexpected package(s): TimeWarp.Architecture.2.0.0-beta.38.nupkg
The package set does not match the packable set.
```

(runs 49456389466, 49466064036, 49472477237, and the run on 4ea6ae6c0). The PRs for 614 through
617 were green because classify skips `pack-only` on a pull request and `ci (publish)` on a PR
does not check the package set, so the split reached master unseen.

Two fixes, one task:

1. **One version line.** `timewarp-templates/Directory.Build.props` stops declaring its own
   version and takes it from `source/Directory.Build.props`. The templates tree does not import
   the root props today, so pick a way that keeps that standalone build working: import only
   the version (a small shared props file that both import, or the templates props importing
   `source/Directory.Build.props`' version property, or MSBuild reading the value). Whatever is
   chosen, `source/Directory.Build.props` stays the line that `ganda repo audit`'s
   `released-version` fix and `dev check-version` edit and read, so an audit bump moves both
   packages. Record the choice and why in that file's comment or Design note.
2. **The package-set check runs before merge.** A pull request that changes a version file, a
   packable project, the template content, or `tools/dev-cli/services/release-packages.cs` runs
   the same package-set verification master runs (the 12 packages of
   `ArchitecturePackableProjectService` at the one version). Find why PR `ci (publish)` packed
   without failing on the beta.38 template (it may not verify, or may not pack the template),
   and close that gap with the least new CI: verify in the existing PR job if it already packs,
   otherwise make classify run `pack-only` (build and pack, no upload) for those paths. Update the
   header comment in `.github/workflows/workflow.yml` and the classify rules to match.

## Requirements

- One `<Version>` value in the repo for all 12 packages. Editing `source/Directory.Build.props`
  alone changes the template package version.
- Both trees are at 2.0.0-beta.39 after this task, and nothing else bumps the version.
- `dev workflow` packing locally produces all 12 packages at 2.0.0-beta.39, and the package-set
  check passes.
- A test or CI proof that a split version (or a missing template package) fails on a pull
  request, not only on master. A test against the classify or package-set rules is enough;
  name the command.
- `dev check-version` still passes.
- The `.github/app-workflows/workflow.yml` source and the generated app workflow stay in agreement
  if the change touches shared CI (`workflow-template-*` endpoints).

## Checklist

- [x] Template version reads from the `source/Directory.Build.props` line; the comment says so
- [x] Local pack of the 12 packages at 2.0.0-beta.39 passes the package-set check
- [x] Find why PR `ci (publish)` missed the split; record it in Results
- [x] PR CI runs the package-set check for version, packable-project, template, and
      package-rule changes
- [x] Proof that a split version fails on a pull request
- [x] Workflow header comment and classify rules updated
- [ ] `./bin/dev build`, `dev check-version`, `ganda repo audit`, `./bin/dev template-smoke`
- [ ] After merge: master CI on the merge commit is green (operator step; the beta.39 release
      waits on it)

## Notes

- Source: Steven 2026-12-16, asked to release beta.39; master CI red since the 614 merge. He
  approved this fix in this repo and said ganda is already updated, so no ganda change here.
- Version line history: `25700520f` (beta.34), `5c4d31268` (beta.37) and `8deb66bd4` (beta.38)
  edited both files; `be6b000dc` (beta.39, audit fix) edited only `source/`.
- The 615 merge run also failed template-smoke: web-server integration tests
  `Agent_Skill_Digests_Should_Match_The_Served_Bytes` and
  `Description_Attribute_Should_Reach_The_Document`. The 616 and 617 merge runs passed that job.
  Not in scope. If either fails again on this task's PR or merge run, record it in Results.

## Session

- Created: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-16)
