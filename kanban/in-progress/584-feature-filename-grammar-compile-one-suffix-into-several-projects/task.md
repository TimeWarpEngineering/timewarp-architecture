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

- [ ] Grammar JSON include-list form and generator
- [ ] Regenerated outputs committed; drift check passes
- [ ] Analyzer and skill updated
- [ ] `dev template-smoke --matrix`

## Session

- Created: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-09), task 580 fold-in
