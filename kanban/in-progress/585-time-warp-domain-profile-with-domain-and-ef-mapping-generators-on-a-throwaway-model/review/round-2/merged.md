# Round 2 — merged findings
**Date:** 2026-12-10
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

No issues.

## Prior round

Round 1 raised no findings, so there are no prior M# IDs to carry. Those files stay as written.

## Duplicates / conflicts

None. One reviewer.

## Evidence

The review prompt listed no screenshots, and this task kitchen has no `evidence/` directory. No screenshot was viewed.

## Checked, not filed

- **Restatement vs card.** The goal restatement matches the requirements, including Q2 (a), the compile-only Ramani reference, the second model, and the throwaway (not Role). No misread under `## Learnings`.
- **Profile home.** The card and the restatement name the attributes project. The profile remains `internal` in `source/container-apps/web/platform/domain-model/domain-profile-model.cs`, compiled into web-domain and web-infrastructure by the `*-model.cs` include. `source/analyzers` does not suppress CA1034; `source/container-apps/Directory.Build.props` does. An internal profile can compile into both layers. Results and the file's Design region state the move.
- **Builder DLL.** Unchanged since round 1. `WebServer_Should_HaveNoRamaniPackageInItsGraph` asserts no Ramani library, and Results state that `TimeWarp.Builder` still arrives through `TimeWarp.Terminal`.
- **CI fix, typed-id references.** `FrameworkReferences` keeps trusted assemblies whose directory is `typeof(object)`'s directory. `Should_Not_Emit_Ef_Without_ValueConverter` still asserts the generated text does not contain `ValueConverter`. `TypedIdCollector.BuildEfModel` still returns no EF model when the open generic `ValueConverter` is absent, and the EF cases still add `EfStubs`. Results record the whole `timewarp-architecture-sourcegenerator-tests` project as passing. This is the resume note's harness fix.
- **CI fix, PK010.** The source-generator test project no longer references `foundation-domain`. `CompileFoundationDomain` emits that project's `.cs` files plus the SDK implicit usings, and `Emit` requires success. `architecture-conformance-tests` is recorded as passing with `Check_Should_FindNoRefusedEdge` included. The refusal check was not edited.
- **Generators.** Domain output remains the aggregate partial (`Entity<TId>`, `IAggregateRoot`, backing lists, private constructor, private-set properties, owned navigations), value objects with the MaxLength guards, and enums. Operations are absent. EF output follows the Role sketch: table, schema, typed-id conversion, `OwnsMany`, field access, Version pin. `EnableEntityTypeConfigurationGeneration` stays inside the template `postgres` region. Goldens for Widget, WidgetTag, WidgetPart, and Gadget match that shape.
- **Results record.** `## Results` and `### How to validate` cover the original build, the three test files, each matrix variant, and the CI fix pass (build, source-generator tests, conformance tests). Gates were not re-run.
