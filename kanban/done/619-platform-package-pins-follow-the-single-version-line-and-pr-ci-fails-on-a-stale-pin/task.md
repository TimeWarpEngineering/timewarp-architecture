# Platform package pins follow the single version line and PR CI fails on a stale pin

## Description

v2.0.0-beta.39 published all 12 packages, then the release run's last step failed (run
49747822935, `template-publish-smoke`). The published template generates an app whose root
`Directory.Packages.props` pins the 11 platform packages at 2.0.0-beta.38:

```
TimeWarp.Foundation.Domain: Version="2.0.0-beta.38" (expected "2.0.0-beta.39")
... Foundation.Contracts, .Application, .Infrastructure, .Server, TimeWarp.Modules,
$(TwArchitectureAnalyzersPackageId), $(TwArchitectureGeneratorsPackageId),
$(TwArchitectureAttributesPackageId), TimeWarp.Identity, TimeWarp.402
Template publish smoke FAILED
```

Same root cause as task 618. The version lives in `source/Directory.Build.props`; the
`ganda repo audit --fix` `released-version` fix bumps only that line. The platform pins in root
`Directory.Packages.props` are another hand copy ("equals <Version>, bumps in the same commit").
618 tied the template package version to the source line but left the pins at beta.38.

Nothing caught it before publish:

- `dev check-version` passed with pins at beta.38.
- Pre-merge `dev template-smoke` rewrites the pins to the target version before it builds
  (`tools/dev-cli/services/template-smoke/template-smoke-platform-pins.cs` calls
  `PlatformPinRules.RewritePins`), so it never sees the pins as committed.
- Only `template-publish-smoke`, after the push to nuget.org, reads them as written
  (`tools/dev-cli/endpoints/template-publish-smoke-command.cs`, `PlatformPinRules.TryEvaluatePlatformPins`).

Two fixes, one task:

1. **The pins cannot drift.** Preferred: the 11 platform pins take their version from the one
   line (`$(TimeWarpSourceVersion)` from 618, or the same mechanism), so an audit bump moves them.
   Check that a generated app still gets a literal, restorable version (the template ships the
   root `Directory.Packages.props` into the app, where `source/Directory.Build.props` may not
   exist or may carry the app's own version). If a property cannot be carried into a generated
   app correctly, keep literals and make the template engine or the pack step write them, or keep
   literals and rely on fix 2 alone. Record the choice and why in the props comment.
2. **A stale pin fails before merge.** `dev check-version` fails when any platform pin
   (`PlatformPinRules`' include list) differs from `<Version>`, and the PR package-set check
   added by 618 (or `ci (fast)`) runs it, so the PR goes red. The pre-merge template smoke stops
   hiding the problem: evaluate the committed pins against `<Version>` before `RewritePins`, or
   state in its Design region why the rewrite stays and which gate covers the pins instead.

Then bump to 2.0.0-beta.40: `source/Directory.Build.props` `<Version>` and every platform pin at
2.0.0-beta.40 in this task's change. beta.39 is published and cannot be reused.

## Requirements

- After this task, `<Version>` and all 11 platform pins read 2.0.0-beta.40.
- Editing the version line alone (as the audit fix does) either moves every pin, or makes
  `dev check-version` and PR CI fail and name each stale pin.
- A test proves a stale pin fails `dev check-version` (or the PR gate), not only
  `template-publish-smoke`.
- The pre-merge template smoke no longer passes on committed stale pins, or its Design region
  names the gate that does.
- `dev template-smoke` passes; a local pack of the 12 packages at 2.0.0-beta.40 passes the
  package-set check.
- The `AGENTS.md` "Before a PR" line about bumping `<Version>` and the platform pins in the same
  commit is updated to match what is now enforced.

## Checklist

- [x] Pick the pin mechanism (derived or literal plus check); record why in the props comment
- [x] `dev check-version` fails on a stale platform pin and names it
- [x] PR CI runs that check for version and package-set paths
- [x] Pre-merge template smoke reads committed pins before rewriting, or Design names the gate
- [x] Test: a stale pin fails the pre-merge check
- [x] Version and all 11 pins at 2.0.0-beta.40
- [x] `AGENTS.md` bump rule updated
- [x] `./bin/dev build`, `dev check-version`, `./bin/dev template-smoke`, local pack at beta.40

## Notes

- Source: Steven 2026-12-16, "file it, launch it and release it when it's green", after the
  beta.39 publish smoke failed. The launcher cuts beta.40 once master CI on the merge is green.
- beta.39 stays on nuget.org. Its generated apps restore beta.38 platform packages; there was no
  platform library change between beta.38 and beta.39 (`git diff v2.0.0-beta.38 v2.0.0-beta.39
  -- source/foundation source/libraries source/analyzers` is empty), so they build and run.
- 618's implementer noted the pins were left at beta.38; its review passed it. A pin that must
  equal `<Version>` needs a check, not a note.

## Session

- Created: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-16)
