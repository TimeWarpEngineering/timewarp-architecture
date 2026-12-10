# Round 1 — merged findings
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

## Duplicates / conflicts

None. One reviewer.

## Evidence

The review prompt listed no screenshots, and this task kitchen has no `evidence/` directory. No screenshot was viewed.

## Checked, not filed

- **Restatement vs card.** The goal restatement matches the requirements, including Q2 (a), the compile-only Ramani reference, the second model, and the throwaway (not Role). No misread under `## Learnings`.
- **Profile home.** The card and the restatement name the attributes project. The profile is `internal` in `source/container-apps/web/platform/domain-model/domain-profile-model.cs`, compiled into web-domain and web-infrastructure by the `-model.cs` include. That home is sound: the attributes project sits under `source/analyzers`, where `AnalysisLevel` is `latest-all` and CA1034 is not suppressed, and a public profile there would need public nested stereotypes. `source/container-apps/Directory.Build.props` already suppresses CA1034. Results and the file's Design region state the move.
- **Builder DLL.** The card asks for a published server with no Ramani or Builder assembly. `web-server/obj/project.assets.json` has no Ramani library. `TimeWarp.Builder` is in that graph through `TimeWarp.Multiavatar` → `TimeWarp.Terminal`. On web-domain, Ramani's own Builder edge is runtime `_._` because the reference is `ExcludeAssets="runtime"`. The test's narrowed assertion matches that graph, and Results say why.
- **Generators.** Domain output is the aggregate partial (`Entity<TId>`, `IAggregateRoot`, backing lists, private constructor, private-set properties, owned navigations), value objects with the MaxLength guards, and enums. EF output follows `role-entity-type-configuration-infrastructure.cs` and the sketch. `EnableEntityTypeConfigurationGeneration` is inside the template `postgres` region. The recorded smoke list matches `SmokeMatrix` in `template-smoke-matrix.cs`.
- **Results record.** `## Results` and `### How to validate` cover build, the three test files, and each matrix variant. Gates were not re-run.
