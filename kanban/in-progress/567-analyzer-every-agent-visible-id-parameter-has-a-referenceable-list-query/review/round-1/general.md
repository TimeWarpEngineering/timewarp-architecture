# Round 1 — general
**Date:** 2026-12-05
**Scope reviewed:** branch `task/567-analyzer-every-agent-visible-id-parameter-has-a` vs merge-base `d2561135e`. Product change is `8ad7f5f73`: TWA0055 `AgentIdReferenceAnalyzer`, `[HandlerStamped]`, `IsTypedId` made public, release tracking, analyzer tests, and the referenceable-resources skill note.

## Summary

TWA0055 warns when an agent-visible `[CatalogAction]` (`Visibility` has the Agent flag) takes a `[TypedId]` — a constructor parameter, or a public property one level down on a complex parameter — that no well-formed `[ReferenceableResource]` contract names, unless that member carries `[HandlerStamped(reason)]` with a non-blank reason. The lookup set is the same marked-contracts-plus-this-compilation set `ResourceReferenceRegistryGenerator` emits, matched by `IdTypeName`. Guid parameters are out of scope, which matches the task body.

The implementer restatement matches the original task. "First explicit constructor" and one property level are how TimeWarp.State 12.0.0-beta.20 catalogs parameters and how `CatalogAgentSchema` describes a complex parameter. `[HandlerStamped(reason)]` is the marker the task asked for ("mark the parameter as stamped by the handler"). Nullable and collection unwrapping still requires the element to be a typed id. No misread.

`ActionVisibility.Agent` is 2 and `Both` is 3 (`[Flags]`), so the hardcoded flag matches the package the repo references. Current agent-visible actions pass Guid (`credentialId`, `feedbackItemId`, `command.RoleId` on the generated route property) or non-id parameters; the typed-id structs (`RoleId`, `CredentialId`, `FeedbackItemId`, `PrincipalId`) are not what those actions expose. Listing that Guid gap under Results satisfies the checklist. The recorded `./bin/dev build` (0 warnings) and the 13/13 analyzer tests, plus the shared-shape regression tests and `lint-skills`, cover the diff.

Risk is low. The rule is forward-looking: it will not fire until an agent-visible action takes a typed id.

## Issues

<!-- None. -->
