# Template smoke uses a per-run package cache so concurrent smokes do not collide

## Description

`dev template-smoke` packs this branch's platform packages as version `2.0.0-smoke` and
restores them through the user-wide NuGet cache (`~/.nuget/packages/<id>/2.0.0-smoke`).
Two smokes on one machine (two task walks in two worktrees) share that folder. One run
rewrites the packages while the other is building, and the other fails.

Seen on the task 560 walk, 2026-12-02: the implementer's local smoke ran 500 seconds and
exited 1 at about 14:36Z with `error MSB3030` in the generated `timewarp-testing-tests`
project. Four `timewarp.*/2.0.0-smoke` DLLs were "not found". They had been rewritten
seconds earlier. Rebuilding that one project passed. The other writer was not identified.

## Requirements

- Two `dev template-smoke` runs on the same machine, in different worktrees, at the same
  time, do not read or write each other's smoke packages.
- Pick one: a package folder per run (`RestorePackagesPath` / `NUGET_PACKAGES` under the
  smoke's work folder), or a version that is unique per run. The per-run folder is the
  simpler one, because nothing else has to learn a new version string.
- A run leaves nothing in `~/.nuget/packages/*/2.0.0-smoke`. The CI step
  `Evict smoke packages from NuGet cache` in `.github/workflows/workflow.yml` goes away
  when nothing writes there.
- `--matrix` runs keep working, and variants inside one run may share that run's folder.

## Goal (implementer restatement)

`dev template-smoke` restores the branch's `2.0.0-smoke` platform packages through the
user-wide NuGet cache, so two smokes in two worktrees overwrite each other's extracted
packages. Make each smoke restore into a package folder under its own work root
(`artifacts/template-smoke/nuget-packages`), so nothing it builds reads or writes
`~/.nuget/packages/*/2.0.0-smoke`.

Acceptance:

- Every process the smoke starts after packing (generate, restore, build, runfiles, the
  generated dev CLI, aggregators, app tests) restores into the run's own folder. The user
  cache is only a read-only fallback for nuget.org packages.
- The run removes `2.0.0-smoke` entries from its own folder at the start (fresh bits) and
  at the end, and removes legacy `2.0.0-smoke` leftovers from the user cache so the
  fallback cannot serve stale platform code.
- The initializer import-graph check finds `_content` assets in the run folder or the
  fallback.
- The CI step `Evict smoke packages from NuGet cache` is gone; CI keeps the generated
  app's package set cached.
- `--matrix` variants share the run's folder. `dev build` passes; a unit test covers the
  folder/env/eviction helper; `dev template-smoke` passes.

## Checklist

- [ ] Find where the smoke sets the package version and the restore source (`tools/dev-cli/`)
- [ ] Give each run its own package folder, or its own version
- [ ] Remove the CI evict step if the user-wide cache is no longer written
- [ ] Test: two smokes started together in two worktrees both pass
- [ ] `dev template-smoke` passes

## Session

- Created: 23acda48-c1c1-412d-a849-7c8fe2ca05da (2026-12-02)

## Notes

Source: walk retro of task 560 (PR #741), finding 3. Evidence was the implement session's
terminal log for the smoke command.
