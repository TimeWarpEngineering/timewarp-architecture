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

## Checklist

- [ ] Grammar JSON include-list form and generator
- [ ] Regenerated outputs committed; drift check passes
- [ ] Analyzer and skill updated
- [ ] `dev template-smoke --matrix`

## Session

- Created: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-09), task 580 fold-in
