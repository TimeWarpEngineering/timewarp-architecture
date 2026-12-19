# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 837ba004af7b6660f07c0a3016fc06621e09dbb2..255180ad63f23135e76c5cdff9b086eac3bc85e8
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-5)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

No findings.

## Reviewer summary

Round 1 reviewed the task 638-011 change (commit 62b9d60e7 plus the kanban land commit 255180ad6) against task.md and the implementer's restatement. The restatement is a copy of the task spec, so there was no misread to record.

What the change does: a new `PrincipalsModel` in `timewarp-identity/principals/` makes Principal a non-root «Entity» generated into `TimeWarp.Identity` (`UseHolderNamespace`), with `StoreOwnedVersion: true`. `PrincipalKind` and `CreatedAt` are `ReadOnly`. `DisplayName` and `MergedIntoPrincipalId` are optional (0..1). `IsActive` and `IsFundedAndActive` are derived members whose bodies are on the hand-written partial. The hand-written `principal.cs` drops the constructor and stored properties and keeps `Create`, `Snapshot`, `Promote`, `MergeInto` and the other behavior.

What was checked:
- **Golden:** `goldens/domain-model/principals/principal.g.cs` has the same private constructor as before: 8 parameters in the same order, ending in `long version` and calling `base(id, version)`. It has the same getter and setter accessibility, and it stays off `IAggregateRoot`.
- **Golden collection:** `dev regenerate-generated` already collects goldens from `timewarp-identity` (`GeneratedDomainModels.EmitProjectNames`).
- **Version switch:** the `StoreOwnedVersion` support from 638-004 exists in the reader and the emitter.
- **Internal access:** `timewarp-identity` grants `InternalsVisibleTo` to `timewarp-identity-tests`, so the test can call the internal `PrincipalsModel.Definition()`.
- **Version tests:** the two store contract tests the record names exist and are wired into both the in-memory and EF suites: `Add_of_nonzero_version_snapshot_persists_that_version` and `Conflicting_update_throws_with_expected_and_actual_versions`.
- **Design region:** reconciled. The stale "not modelled yet / task 638-011" text is gone, and the `IsFundedAndActive` wording now matches the code, which includes the not-merged condition.
- **Skill:** `tw-aggregate-pattern` moves Principal into the modelled list and out of the not-modelled `TimeWarp.Identity` bullet. Credential and SiteSettings still point to tasks 638-012 and 638-013.
- **Implementer's record:** it covers every requirement in the spec. `apicompat --strict-mode` and an ILSpy member comparison show the public API and members unchanged; the only difference is the analyzer-only `TypeStemIdentifier` attribute on the id parameter. `has-pending-model-changes` is clean. The targeted test run covers the model, behavior, host mapping and both store contracts, and build, lint-skills, check-version, template-smoke and audit all passed.

Per the recorded-gates rule, I ran no build, test, audit or hooks. I found no issues. I added the review disposition (clean) to `## Results` and the reviewer line to `## Session` in `work.md`, and left them unstaged for the host. Follow-ups: none.
