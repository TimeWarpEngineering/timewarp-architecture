# Feature-filename grammar: compile one suffix into several projects

## Description

Let one feature-filename suffix compile into several projects (task 580, Q1 (i), Steven
2026-12-09). Today the grammar maps one layer to one project `{family}-{layer}` with one
`Compile` glob, so a `model` layer would create a `web-model` project. The model-sourced
aggregate needs `-model.cs` compiled into both `web-domain` and `web-infrastructure`.

Source: task 580, `rfc/rfc.md` (RFC, ballots, Tally, **Steven's resolution** 2026-12-09, **Fold-in proposal**). Read those sections before starting.

## Requirements

- An include-list form in `source/analyzers/timewarp-architecture-convention-analyzers/feature-filename-grammar.json`:
  one suffix, several projects. `-model.cs` → `web-domain` and `web-infrastructure`.
- `tools/dev-cli/services/feature-filename-grammar-generator.cs`, the generated
  `feature-filename-grammar.g.cs` and `source/container-apps/{web,api,grpc}/msbuild/feature-filename-grammar.g.props`,
  `dev regenerate-generated`, and the fast-group drift check all handle it.
- TW0001 and the feature-placement rules accept `-model.cs`. `tw-feature-placement` documents it.
- No model file exists yet; prove it with a test fixture, not Role.

## Goal (implementer restatement)

Add a third kind of layer to the feature-filename grammar: a **shared layer**, one filename suffix
that has no project of its own and compiles into each project in its include list. The registry
gains `"sharedLayers": { "model": [ "domain", "infrastructure" ] }`, so a `*-model.cs` file under a
family's `features/` or `platform/` tree compiles into `{family}-domain` and
`{family}-infrastructure`, and no `{family}-model` project is implied.

Acceptance:

- The generator parses and validates the new key: each target is a routed layer, the list is
  non-empty with no duplicates, the name is not also a routed or unrouted layer, suffix nesting
  is still refused, and functions still map only to routed layers.
- The generated `.g.props` adds the `-model.cs` globs to the domain and infrastructure Compile
  groups (no `web-model` group), lists `model` in the membership-guard regex and layer items
  (with the target projects as metadata), and the `.g.cs` `Layers` set includes `model`, so
  TWA0015/TWA0016 parse `-model.cs` like any layer (`x-handler-model.cs` is TWA0015).
- `dev regenerate-generated` output is committed and the drift tests pass.
- A test fixture (not Role) proves through MSBuild evaluation that a `-model.cs` file lands in
  the domain and infrastructure projects' Compile items and in no other layer project.
- `tw-feature-placement` documents `sharedLayers` and `-model.cs`. TW0001 (kebab filenames)
  needs no change: `-model.cs` is kebab.

## Checklist

- [x] Grammar JSON include-list form and generator
- [x] Regenerated outputs committed; drift check passes
- [x] Analyzer and skill updated
- [x] `dev template-smoke --matrix`

## Results

The feature-filename grammar gains a `sharedLayers` include-list form: one suffix with no project
of its own that compiles into each routed layer project it lists. `feature-filename-grammar.json`
registers `"model": [ "domain", "infrastructure" ]`, so a `*-model.cs` file under a family's
`features/` or `platform/` tree compiles into `{family}-domain` and `{family}-infrastructure`, and
no `{family}-model` project is implied. The generator
(`tools/dev-cli/services/feature-filename-grammar-generator.cs`) parses and validates the key (each
target must be a routed layer, the list is non-empty with no duplicate, the name is not also a
routed or unrouted layer, suffix nesting is still refused, and a function cannot map to a shared
layer). It emits the `-model.cs` globs inside the domain and infrastructure Compile groups, adds
`model` to the membership-guard regex and the layer items (with `Projects` metadata), and adds it
to the analyzer's `Layers` set, so `roles-model.cs` passes TWA0015/TWA0016 and
`roles-handler-model.cs` is TWA0015. The four generated files were rewritten with
`dev regenerate-generated` and committed; the fast-group drift check needed no change because it
already iterates `FeatureFilenameGrammarGenerator.OutputRelativePaths`. A new MSBuild evaluation
fixture (throwaway `widgets-model.cs` and `gadgets-model.cs`, not Role) proves the Compile items.
`tw-feature-placement` documents `sharedLayers` and `-model.cs`, including that a type in a model
file must be `internal` because the file compiles into two assemblies. TW0001 needs no change:
`-model.cs` is kebab-case.

Gates:

- `./bin/dev build`: PASS, 0 errors, 0 warnings.
- `./bin/dev test tests/tools/dev-cli-tests/feature-filename-grammar-generator-tests.cs`: PASS 5/5 classes (Emit_Given_SampleJson, Emit_Given_SharedLayer, Validate_Given_, Repo_Given_, Msbuild_Given_ModelFixture). Project-hosted file, not a standalone runfile (no `#if !JARIBU_MULTI` guard).
- `./bin/dev test tests/analyzers/timewarp-architecture-analyzers-tests/feature-filename-grammar-analyzer-tests.cs`: PASS 2/2 classes (Should_Enforce_Feature_Filename_Grammar, Should_Keep_Grammar_Registry_In_Sync). Project-hosted file, not a standalone runfile.
- `./bin/dev lint-skills`: PASS, 17 skills linted.
- `./bin/dev template-smoke --matrix`: Template smoke SUCCEEDED; SmokeDefault, SmokeNoPostgres, SmokeNoApi, SmokeNoWeb, SmokeNoGrpc, SmokeNoYarp, SmokeWebOnly all OK.
- No package reference changed, so `dev deps check` does not apply. No UI changed, so no screenshot evidence.

### How to validate

Smoke:

1. `./bin/dev regenerate-generated` then `git status --short` on the grammar outputs.
2. `./bin/dev test tests/tools/dev-cli-tests/feature-filename-grammar-generator-tests.cs tests/analyzers/timewarp-architecture-analyzers-tests/feature-filename-grammar-analyzer-tests.cs`.
3. Read `source/container-apps/web/msbuild/feature-filename-grammar.g.props`.

Expect:

1. No diff: the committed `.g.cs` and three `.g.props` match the JSON.
2. All seven classes pass. `Msbuild_Given_ModelFixture` shows `dotnet msbuild -getItem:Compile` puts
   both fixture model files in `web-domain` and `web-infrastructure` and in no other layer project.
3. The `web-domain` and `web-infrastructure` Compile groups each carry the `*-model.cs` globs for
   both tree roots, there is no `'web-model'` condition, the regex includes `model`, and
   `<FeatureFilenameGrammarLayer Include="model" Projects="web-domain;web-infrastructure" />` is listed.

### Review

Round 1, effort 2, roster general (Grok session `01a25eba-c019-75f1-9c76-310bdda4983b`, 2026-12-10). Counts: bug 0 open / 0 fixed / 0 wontfix, suggestion 0, nit 0. Final open count 0. Disposition: clean. No misread between `## Goal (implementer restatement)` and the task. Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Session

- Created: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-09), task 580 fold-in
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session cc6d96f9-ec62-4c0a-8953-01e43a542d25, max-turns 500, Done — 2026-12-10T05:29:57Z
- Review oracle: general, Grok session 01a25eba-c019-75f1-9c76-310bdda4983b (2026-12-10), effort 2, disposition clean
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a25eba-c019-75f1-9c76-310bdda4983b, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-10T06:59:42Z

## Review

- Round 1: Done
