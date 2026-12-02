# Round 2 — general
**Date:** 2026-12-02
**Scope reviewed:** fix delta `70124ab8e..ae13bb464` (product files: `readme.md`,
`skills/tw-architecture-start/SKILL.md`, `tests/tools/architecture-start-tests/*`,
`tests/tools/architecture-start-sandbox/architecture-start-sandbox-support-tests.cs`) and the
updated `task.md` Goal restatement and `## Results`.

## Summary

The fix pass addresses all four round-1 findings. `SdkFeatureBand` is now derived from
`SdkVersion`, and the skill and readme document tests read the pin, the backticked band, and the
install command from the model constants, so a pin bump fails those tests until both texts move.
The sandbox ids were renamed to `sdk-probe` and `brand-product-name`, the model `Maps` was kept in
step (no stale ids remain outside `kanban/`), and the sandbox Design region states what each
scenario proves. The three repo-root walks collapsed into `ArchitectureStartRepo`. No new defects
in the delta.

## Re-verification of round-1 findings

- **M1 — fixed.** `architecture-start-documents-tests.cs` builds the skill and readme phrases
  from `SdkVersion`, `` `{SdkFeatureBand}` ``, and `SdkInstallCommand`; the readme badge is built
  from the band. `SdkFeatureBand` is `FeatureBand(SdkVersion)` (major.minor plus trailing dot),
  and `Pin_Should_MatchGlobalJson` still ties `SdkVersion` to `global.json`. Readme text
  (`11.0.100`, `` `11.0.` ``, `dotnetup sdk install 11.0.100`, `global.json`) and skill text
  contain each phrase.
- **M2 — fixed.** `dotnetup-when-sdk-missing` → `sdk-probe` (live SDK in band only);
  `brand-options` → `brand-product-name`, which now fails first if `sourceName` did not rewrite
  `ProductName`, then checks the key is editable. The Design regions of the sandbox support file
  and the model name `SdkProbe_Given_` as the missing-SDK proof. `Maps` uses the new ids;
  `rg` found no old ids outside `kanban/`, and the Pele diagram does not carry sandbox ids.
- **M3 — fixed.** Skill step 1 states the template pin before install, says no `global.json`
  exists yet, and tells the agent to re-read the generated app's `global.json` after step 4.
- **M4 — fixed.** `tests/tools/architecture-start-tests/architecture-start-repo.cs` is the one
  internal helper, in `TimeWarp.Architecture.Bootstrap` (a global using of the project); both
  test files call it and the copies are gone. It is not `#:include`d by the sandbox runfile,
  which does not need it.

## Recorded gates

`## Results` records the post-fix gates: `dev build` 0/0, both test files (8 + 2), the sandbox
runfile (406s, passed), `dev lint-skills` (12 skills), and `ganda repo audit --fix` (44 passed;
the fix landed task 562's kitchen, which is audit policy). That record covers the delta. No gate
or targeted command was run by this review.

## Goal restatement

The fix pass rewrote `## Goal (implementer restatement)`. Acceptance 3 now says self-install and
the proof gates run in the template-smoke app, which states the narrowing that round 1 recorded
as a misread under `## Learnings`. The restatement matches the task as accepted; no new misread.

## Issues

None.
