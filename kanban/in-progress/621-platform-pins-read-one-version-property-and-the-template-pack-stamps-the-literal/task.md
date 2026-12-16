# Platform pins read one version property and the template pack stamps the literal

## Description

The package version should be set in exactly one place: `<Version>` in
`source/Directory.Build.props`. Task 618 made the template package read it. The 11 platform pins
in root `Directory.Packages.props` are still hand-written literals:

- TimeWarp.Foundation.Domain, .Contracts, .Application, .Infrastructure, .Server
- TimeWarp.Modules, TimeWarp.Identity, TimeWarp.402
- `$(TwArchitectureAnalyzersPackageId)`, `$(TwArchitectureGeneratorsPackageId)`,
  `$(TwArchitectureAttributesPackageId)`

Task 619 kept them literal and added a pin check (`PlatformPinRules.FindPinErrors`, run in
`ci (fast)`, the release pipeline, and `dev template-smoke`). Its reason: a generated app ships
this file, and in the app `source/Directory.Build.props` holds the app's own version, so a pin
that reads that line would follow the app's version. The cost: the audit's `released-version`
fix bumps only `<Version>`, so the first walk after every release goes red on the pin check until
someone bumps 11 lines by hand.

Make it one line:

1. The 11 pins use one property, e.g. `Version="$(TimeWarpPlatformVersion)"`, defined once.
2. In this repo that property comes from `source/Directory.Build.props` `<Version>` (reuse the
   618 mechanism, `TimeWarpSourceVersion` in `timewarp-templates/Directory.Build.props`, or share
   it), so editing `<Version>` alone moves every pin.
3. When the `TimeWarp.Architecture` template package is packed, the generated app gets the
   literal platform version (for example `2.0.0-beta.41`), never a property that reads the app's
   own `<Version>`. Use the template engine (`.template.config/template.json` symbol or replace
   at pack) or a pack-time rewrite of the shipped file. Pick one, and record the choice and why
   in the Design or comment of the file that does it. The app's value must not change when the
   app bumps its own version.
4. Keep 619's pin check as the backstop, pointed at the new shape: in this repo, every platform
   pin uses the one property; in a generated app (template-smoke and template-publish-smoke),
   every pin is the literal release version. Its failure text names the pack step, not "bump
   these 11 pins".

## Requirements

- Changing only `source/Directory.Build.props` `<Version>` changes the template package version
  and all 11 platform pins. A test proves it (edit the line in a temp tree, evaluate the pins).
- A generated app's `Directory.Packages.props` has the literal version on all 11 pins, and
  bumping the app's own `<Version>` does not change them. `dev template-smoke` proves it.
- `dev template-smoke` still passes, including its local package feed: the smoke's rewrite to its
  smoke version works on the new shape.
- `dev workflow` pack produces the 12 packages at the current version and the package-set check
  passes.
- The `ci (fast)` pin check passes on this repo and fails on a hand-written literal pin.
- `AGENTS.md` and `documentation/developer/guides/releasing.md` say the version is set in one place
  and nothing else is bumped by hand.
- No version change in this task: stay at 2.0.0-beta.40 unless the audit bumps it, in which case
  that one line is the only edit and every pin follows.

## Checklist

- [ ] One property for the 11 pins, sourced from `<Version>` in this repo
- [ ] Template pack writes the literal version into the generated app; record the mechanism
- [ ] Pin check updated to the new shape and failure text
- [ ] Test: editing `<Version>` alone moves all 11 pins
- [ ] template-smoke: generated app has literal pins that do not follow the app's version
- [ ] `AGENTS.md` and `releasing.md` updated
- [ ] `./bin/dev build`, `./bin/dev template-smoke`, local pack, the pin-rule tests

## Notes

- Source: Steven 2026-12-16, "we should only have one place we set version right?" after 619.
  Approved filing and launching this task.
- 619 Results: the pins were kept literal because a generated app's `source/Directory.Build.props`
  carries the app's version. This task keeps that requirement (the app gets a fixed platform
  version) and moves the literal to pack time.
- If ganda's audit `released-version` fix is the only thing that bumps `<Version>` after a
  release, this task is what lets that bump stand alone. No ganda change is in scope.

## Session

- Created: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-16)
