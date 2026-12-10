# TimeWarp domain profile with domain and EF mapping generators on a throwaway model

## Description

Build the TimeWarp domain profile and the two generators that read a Ramani class model, proven on a
throwaway model, not Role (task 580, Decisions 1 consumer profile, 2.2 Q1 (i), 3C).

Source: task 580, `rfc/rfc.md` (RFC, ballots, Tally, **Steven's resolution** 2026-12-09, **Fold-in proposal**). Read those sections before starting.

Ramani 042 (profiles), 043 (navigability, isDerived, configure lambdas) and 044 (reader source
package, record-emission opt-out) are merged and released on nuget.org at 1.0.0-beta.29. Pin
`TimeWarp.Ramani.Classes` and `TimeWarp.Ramani.Classes.Generators.Sources` at 1.0.0-beta.29 or
newer. The record-emission opt-out is `ClassModelBuilder.Records(RecordEmission)`.

why: groom 2026-12-09, the Ramani blocker is satisfied

## Requirements

- Profile types (AggregateRoot, Entity, ValueObject, Id, Column, Owned, …) in the attributes
  project, which web-infrastructure sees transitively.
- Domain generator in web-domain: aggregate partial structure (header, `Entity<TId>,
  IAggregateRoot`, backing lists, private constructor, properties with private set, owned
  navigations) and value objects. Operations are not generated (Q2 (a)).
- EF mapping generator in web-infrastructure: `IEntityTypeConfiguration` (table, schema, key, id
  converter from the `[TypedId]` metadata, `OwnsMany`, lengths). Emits nothing when Postgres is
  off.
- Model holder is `internal static class XModel` in a `-model.cs` file, `InternalsVisibleTo` the
  domain tests. `TimeWarp.Ramani.Classes` is a compile-only reference (`ExcludeAssets="runtime"`)
  in the generating layers; tests keep a normal reference so `Definition()` runs.
- The model's `.Records(RecordEmission.Off)` keeps Ramani's emitter off.
- `MaxLength` constant naming convention in a Design region.
- Tests: generated output golden for the throwaway model; a second class model in the same
  compilation is not dropped on `typeKey`; published server output has no Ramani or Builder DLL.

## Goal (implementer restatement)

Ship the consumer half of task 580's model-sourced aggregate: the TimeWarp domain profile and the
two generators that read a Ramani class model through `TimeWarp.Ramani.Classes.Generators.Sources`,
proven on a throwaway model (not Role; Role is task 586).

- `DomainProfile` (UML profile "TimeWarpDomain") lives in the attributes project with its nested
  stereotype records: «AggregateRoot», «Entity», «ValueObject», «Id», «Column», «Owned».
- A domain generator, switched on in web-domain, emits for each model with records off and the
  profile applied: the aggregate partial (header, `Entity<TId>, IAggregateRoot`, backing lists,
  private constructor, private-set properties, owned navigations), value objects, and enums.
  Operations are not generated (Q2 (a)); derived and custom-read members are partial declarations.
- An EF mapping generator, switched on in web-infrastructure only when `postgres` is on, emits
  `IEntityTypeConfiguration<T>` per «AggregateRoot»: table, schema, key, the id converter for a
  `[TypedId]` id read from metadata, required and length facets, `OwnsMany` for value-object
  compositions, field access on the backing lists, the `Version` pin.
- The model holder is `internal static class XModel` in a `-model.cs` file. web-domain and
  web-infrastructure reference `TimeWarp.Ramani.Classes` compile-only (`ExcludeAssets="runtime"`),
  web-domain grants `InternalsVisibleTo` to web-domain-tests, and the tests reference Ramani
  normally so `Definition()` runs. `.Records(RecordEmission.Off)` keeps Ramani's emitter off.
- The `MaxLength` constant naming convention is written in a Design region.

Acceptance: a checked-in golden of both generators' output for the throwaway model; the output
compiles against the real foundation and EF Core; a second class model in the same compilation is
generated too (not dropped on `typeKey`); the throwaway model's `Definition()` builds at run time;
the web-server runtime copy-local set has no Ramani or `TimeWarp.Builder` assembly; `dev build` and
`dev template-smoke --matrix` are green.

## Checklist

- [x] Domain profile types
- [x] Domain generator
- [x] EF mapping generator
- [x] Throwaway model, golden and tests
- [x] `dev build`, `dev template-smoke --matrix`

## Session

- Created: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-09), task 580 fold-in
- Implemented: ganda task work implementer pass (2026-12-10)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 7b1a884e-a474-4ff7-8ef3-5f0f23d0fa6c, max-turns 500, Done — 2026-12-10T10:19:54Z
- Reviewer: grok review oracle, effort 3, roster general (2026-12-10)
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a25f77-830e-7520-8a52-5cc95d8387c4, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-10T10:32:07Z
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session aacc7e0c-c6af-4167-ade9-e9cda963d536, max-turns 500, Done — 2026-12-10T10:55:02Z
- Reviewer round 2: grok review oracle, effort 3, roster general (2026-12-10)
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a25f97-add3-78a2-a00b-e902e4e67d32, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-10T11:04:54Z

## Resume note (2026-12-10): ci (fast) red on PR #792

The walk parked at merge: `ci (fast)` failed (run 48527136394) with two test failures. Fix both
on the same PR.

1. `timewarp-architecture-sourcegenerator-tests`:
   `TypedIdSourceGenerator_Tests.Should_Not_Emit_Ef_Without_ValueConverter` fails. The generated
   output for a compilation without EF Core now contains "ValueConverter". The generator must
   emit the EF value converter only when the compilation references the EF `ValueConverter`
   type (decide from the compilation, not unconditionally). Do not weaken or delete the test.
2. `architecture-conformance-tests` `Check_Should_FindNoRefusedEdge`:
   `SourceGeneratorTests -> FoundationDomain refused by PK010` at
   `tests/analyzers/timewarp-architecture-sourcegenerator-tests/timewarp-architecture-sourcegenerator-tests.csproj:29`.
   That project reference breaks the package-layer rule. Give the generator tests what they
   need without referencing `foundation-domain` (for example compile the needed source or a stub
   into the test compilation, as the other generator tests do), or, if the edge is legitimate,
   change the Muundo model with a stated reason. Prefer removing the edge.

- [x] Both fixed; `./bin/dev test --project timewarp-architecture-sourcegenerator-tests` and
      `./bin/dev test --project architecture-conformance-tests` pass locally (record in Results).
- [x] `./bin/dev build` clean.

## Results

Adds the TimeWarp domain profile and two Ramani class-model generators. `DomainProfile`
(`[Profile("TimeWarpDomain")]`: «AggregateRoot», «Entity», «ValueObject», «Id», «Column», «Owned»
with a `NavigationRead` tag, and the `ExactlyOneId` constraint) lives in
`source/container-apps/web/platform/domain-model/domain-profile-model.cs`, not in the attributes
project as the card said: Ramani requires stereotypes to be public records nested in the profile,
CA1034 fires on each one in the attributes project, and the oracle forbids suppressions. A
`-model.cs` file compiles into web-domain and web-infrastructure (task 584's include list), so the
profile is internal there and visible to web-domain-tests. `DomainModelSourceGenerator` (gated by
`EnableDomainModelGeneration`, on in web-domain) emits each aggregate/entity as a sealed partial
class on `Entity<TId>` (plus `IAggregateRoot`), with `MaxLength` constants, backing lists for owned
collections, a private constructor and private-set properties. Derived attributes and
`NavigationRead.Custom` collections are partial properties the author writes. It also emits value
objects as sealed partial records with guard clauses, plus enumerations. It does not emit
operations. `EntityTypeConfigurationSourceGenerator` (gated by
`EnableEntityTypeConfigurationGeneration`, set in web-infrastructure inside the `postgres` region,
and also requiring EF Core relational in the compilation) emits one `IEntityTypeConfiguration` per
aggregate root: table and schema constants, key, `[TypedId]` value converter, column facets,
`OwnsMany` with an owner-id key, and field-access navigations. Shapes outside the first cut get the
error TWE021. The analyzers project compiles the Ramani reader content files
(`TimeWarp.Ramani.Classes.Generators.Sources`) as generated sources in an MSBuild target, so
third-party code needs no suppression. `TimeWarp.Ramani.Classes` is a compile-only reference
(`ExcludeAssets="runtime"`, `PrivateAssets="all"`) in web-domain and web-infrastructure. The
web-server package graph has no Ramani package. Deviation: `TimeWarp.Builder.dll` is still in
web-server's runtime copy-local because `TimeWarp.Terminal` already depended on it before this
change. The test therefore checks that Ramani is absent from the graph, so no copy of
`TimeWarp.Builder` comes from Ramani. Goldens rewrite with `TIMEWARP_UPDATE_GOLDENS=1`. Each
golden file is named by the generator's hint name with every dot segment in kebab case
(`time-warp.architecture.domain-model.widgets.domain.widget.g.cs.golden`), so the
kebab-path-names audit passes.

- `./bin/dev build`: PASS, 0 errors, 0 warnings.
- `./bin/dev test tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-source-generator-tests.cs`: PASS (3 classes, 14 tests: goldens, compile against foundation and EF Core, second model, layer switches, 8 TWE021 shapes).
- `./bin/dev test tests/container-apps/web/web-domain-tests/domain-model/domain-model-definition-tests.cs`: PASS (3 tests: both throwaway models build, two «Id» fails `ExactlyOneId`).
- `./bin/dev test tests/tools/dev-cli-tests/domain-model-runtime-assets-tests.cs`: PASS (3 tests: server copy-local has no Ramani, server graph has no Ramani, domain tests positive control). The first run failed on `TimeWarp.Builder.dll` from `TimeWarp.Terminal`. The test was narrowed as described above and rerun.
- `./bin/dev deps check`: not run; this dev CLI has no `deps` command.
- Audit fix pass (kebab-path-names, 7 golden names): `./bin/dev build`: PASS, 0 errors, 0 warnings; `./bin/dev test tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-source-generator-tests.cs`: PASS (3 classes, goldens matched under the kebab names).
- CI fix pass (`ci (fast)` red, run 48527136394). `TypedIdSourceGenerator_Tests.Should_Not_Emit_Ef_Without_ValueConverter`: the generator already decides from the compilation; the test's `FrameworkReferences` took every trusted platform assembly of the test host, which since this change includes EF Core (Npgsql package), so its "no EF" compilation saw the real `ValueConverter`. `FrameworkReferences` now keeps only the shared framework directory, restoring the test's premise; the test is unchanged. `SourceGeneratorTests -> FoundationDomain` (PK010): the project reference is removed, and the domain-model fixture compiles foundation-domain from its source files into an in-memory assembly, as it does for the ids.
- CI fix pass: `./bin/dev build`: PASS, 0 errors, 0 warnings.
- CI fix pass: `./bin/dev test --project timewarp-architecture-sourcegenerator-tests`: PASS (whole project, including the typed-id and domain-model tests).
- CI fix pass: `./bin/dev test --project architecture-conformance-tests`: PASS (`Check_Should_FindNoRefusedEdge` included).
- `./bin/dev template-smoke --variant <v>` for each matrix variant (same set as `--matrix`, run one at a time to stay inside the command timeout): SmokeDefault, SmokeNoPostgres, SmokeNoApi, SmokeNoWeb, SmokeNoGrpc, SmokeNoYarp, SmokeWebOnly: all SUCCEEDED.

### How to validate

Smoke: `./bin/dev test tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-source-generator-tests.cs tests/container-apps/web/web-domain-tests/domain-model/domain-model-definition-tests.cs tests/tools/dev-cli-tests/domain-model-runtime-assets-tests.cs`, then read
`tests/analyzers/timewarp-architecture-sourcegenerator-tests/goldens/domain-model/*.golden`
(kebab-case names, for example `time-warp.architecture.domain-model.widgets.domain.widget.g.cs.golden`).

Expect: all three files pass. The goldens show `Widget : Entity<WidgetId>, IAggregateRoot` with
`NameMaxLength = 80`, `TagList`/`PartsList` backing lists and partial `IsDiscontinued`/`Parts`;
`WidgetTag`/`WidgetPart` records with `MaxLength`; `WidgetEntityTypeConfiguration` with
`ToTable("widgets", "catalog")`, the `WidgetId` converter and two `OwnsMany` blocks; and a
`Gadget` set from the second model. `DomainModelGenerators_Given_LayerSwitches` shows the mapping
generator emits nothing with its switch off (the Postgres-off case) or without EF Core.

### Review

Round 1 (2026-12-10) raised no findings. Round 2 (2026-12-10) re-reviewed the branch after the `ci (fast)` fix pass. Roster: general. Effort: 3. Disposition: clean. Final open count: 0. No wontfix and no escalation. The goal restatement matches the card; no misread.

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.

## Depends on

- 584

## Review

- Round 1: Done
- Round 2: Done
## Parked

2026-12-10 at merge: PR #792 CI is red; refusing merge. check 'ci (fast)' (run 48527136394) concluded failure.

No failing command output.
