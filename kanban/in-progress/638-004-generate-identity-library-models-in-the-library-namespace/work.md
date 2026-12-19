## Goal (implementer restatement)

Generate identity library models in the library namespace

- A model can put its generated domain types in the holder's namespace instead of `<holder>.Domain`. Name the switch (a profile tag or a model-level setting) in the profile Design region. Web models keep `.Domain`.
- `dev regenerate-generated` writes the goldens of models compiled into `timewarp-identity` under `goldens/domain-model/<model>/`, and the fast CI group's diff check covers them.
- `timewarp-identity-tests` can run a library model's `Definition()` (a normal `TimeWarp.Ramani.Classes` reference, as `web-domain-tests` has). `domain-model-runtime-assets-tests` still shows no Ramani package in the web server's graph.
- Tests assert the generated namespace for both settings.
- Store-owned version: an «Entity» can ask for a generated constructor that takes a trailing `long version` and calls `base(id, version)`. Name the switch (a profile tag on «Entity») in the profile Design region. Models without it keep `base(id)` and their goldens do not change. Analyzer tests assert both constructor shapes. 638-011, 638-012 and 638-013 set it and keep their `Snapshot(version)` methods on the hand-written partial.
- Generators live in `source/analyzers/timewarp-architecture-analyzers/generators/`. The profile is `source/container-apps/web/platform/domain-model/domain-profile-model.cs`; `timewarp-identity` compiles a copy of it (`CompileDomainProfile` in `timewarp-identity.csproj`), so the profile file stays the one source.


- Holder-namespace switch in the generator
- Store-owned version constructor switch
- Library goldens in `dev regenerate-generated` and the CI diff
- Library tests can call `Definition()`
- Analyzer tests; runtime-assets test still green

## Session

2026-12-19 — Implementation in the claimed 638-004 worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-19T04:21:04Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 28bf82dc-459e-4cc6-b3b7-c37e0f14c065, max-turns 80, artifacts verdict.json — 2026-12-19T04:23:27Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-19T04:29:18Z

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
## Notes

The web-infrastructure project references timewarp-identity in this repository. The existing Release build emits both projects' sources. Fast CI checks the entire GeneratedDomainModels.GoldenRelativeDirectory for changes and untracked files. There are no identity models to snapshot yet. Tasks 638-011 through 638-013 own the ports and their Snapshot methods.

The build caught the file length limit and a redundant local in the first test draft. The entity tests now have their own file. Their first run caught a missing brace in the embedded model, fixed before rerunning that file.

## Results

The shared domain profile now supports UseHolderNamespace for all domain types in a model and StoreOwnedVersion for entities whose stores restore a snapshot version. Existing web models retain their namespace and constructor defaults. Regeneration collects identity library output alongside web goldens. Identity tests can load Ramani while the web server package graph remains Ramani-free.

### How to validate

Smoke the entity generator with both defaults and each option separately. Expect the entity and value object to share the selected namespace and only the versioned constructor to forward a trailing long to the base class. Regenerate the goldens and expect no diff for existing models.

- `./bin/dev build` passed with 0 errors and 0 warnings.
- `./bin/dev test` ran these project files together through class filters. None is a standalone JARIBU_MULTI runfile.
  - `tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-entity-tests.cs` passed all three cases on the targeted rerun.
  - `tests/tools/dev-cli-tests/domain-model-runtime-assets-tests.cs` passed, including the identity runtime references and web server exclusions.
  - `tests/tools/dev-cli-tests/generated-domain-models-tests.cs` passed all three classes.
- `./bin/dev regenerate-generated` passed with no generated diff.
- `./bin/dev check-version` passed.
- `./bin/dev template-smoke` passed for the default generated app.
- `ganda repo audit --fix` passed all 47 checks with 0 warnings.

### Round 1 fixes

M1 updates tw-aggregate-pattern with the model-wide namespace switch, per-entity version forwarding, library goldens and the remaining SiteSettings gap. M2 corrects the enum namespace in the reader's Design region. Neither changes runtime behavior.

- `./bin/dev build` passed with 0 errors and 0 warnings.
- `tests/tools/dev-cli-tests/domain-model-runtime-assets-tests.cs` has no standalone JARIBU_MULTI guard. `./bin/dev test --project dev-cli-tests --filter-class RuntimeCopyLocal_Given_RamaniCompileOnly` passed.
- `./bin/dev lint-skills` passed all 17 skills and both evaluation specifications.
- `ganda repo audit --fix` passed all 47 checks with 0 warnings.

### Review disposition

Round 2 (reviewer-claude, claude-opus-5-5, head 387cb0b2): clean. M1 (tw-aggregate-pattern stale) is fixed, and M2 (reader Design comment) is fixed. No findings are open, there is no wontfix, and there are no accepted exceptions.
