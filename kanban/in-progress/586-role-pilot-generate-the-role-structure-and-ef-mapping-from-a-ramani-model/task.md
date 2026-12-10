# Role pilot: generate the Role structure and EF mapping from a Ramani model

## Description

Switch Role to model-sourced generation and prove nothing changed (task 580 Decisions 3C, 4B, 5, 6;
Q2 (a), Q3).

Source: task 580, `rfc/rfc.md` (RFC, ballots, Tally, **Steven's resolution** 2026-12-09, **Fold-in proposal**). Read those sections before starting.

## Requirements

- `roles-model.cs` with the TimeWarp domain profile applied. Split `role-domain.cs`: the
  generated partial holds structure; the hand-written partial keeps factories, the four operations
  (wholly hand-written), `AgentScopes` ordering, `IsProductRole`, `EnsureDetails` and
  `Invariants`. `permission-grant-domain.cs`, `agent-scope-grant-domain.cs` and
  `RoleEntityTypeConfiguration` become generated (same class name and public constants).
- State in the resolution text that the model is the source of structure, not of the rule set.
- Decision 5 edits: `role-domain.cs` Design region, a "Model-sourced aggregate" section in
  `tw-aggregate-pattern`; Roles becomes the model-sourced golden, Profile stays the hand-written
  exemplar.

## Proof (all must hold, or Role stays hand-written and the task reports which model fact failed)

- No public, protected, or EF-bound non-public member diff (private constructor, backing fields) on
  `Role`, `PermissionGrant`, `AgentScopeGrant`, `RoleEntityTypeConfiguration`.
- `dotnet ef migrations has-pending-model-changes` through the design-time factory (or a
  `HasPendingModelChanges()` test) is clean.
- TWA0039 to TWA0043 clean; `dev build` 0 warnings.
- Existing Role tests pass with no test file edited.
- Generated files checked in as a golden, diffed by the fast CI group.
- `RolesModel.Definition()` test passes.
- Published server output has no Ramani or Builder assembly.
- `dev template-smoke --matrix` green.

## Goal (implementer restatement)

Move Role from hand-written structure to structure generated from a Ramani class model, using the
task 585 profile and generators, and prove the switch changes nothing observable.

- Add `roles-model.cs` (`internal static class RolesModel` in the Roles slice namespace, records
  off, TimeWarp domain profile applied): «AggregateRoot» Role (table `identity.roles`, «Id»
  `RoleId`, `Name`, `Description`, derived `IsProductRole`), «ValueObject» `PermissionGrant` and
  `AgentScopeGrant` (one `string` with MaxLength 128 / 64, NonBlank), and two owned compositions on
  `role_permissions` / `role_agent_scopes` with fields `PermissionList` / `AgentScopeList`;
  `AgentScopes` keeps its hand-written catalog-order read (NavigationRead.Custom). Operations stay
  out of the model (Q2 (a)).
- `role-domain.cs` keeps only behavior: both `Create` factories, the four operations,
  `AgentScopes` ordering, `IsProductRole`, `EnsureDetails`, `Invariants`. The two value-object
  files and `RoleEntityTypeConfiguration` are deleted and generated (same names and public
  constants).
- Decision 5 text: the `role-domain.cs` Design region, the 461 supersession, a "Model-sourced
  aggregate" section in `tw-aggregate-pattern` (Roles is the model-sourced golden, Profile stays the
  hand-written exemplar), and the statement that the model is the source of structure, not of the
  rule set.

Acceptance: an API diff of the four types (public, protected, and the private constructor and
backing fields EF binds) shows no change; the EF model has no pending change against the migration
snapshot; `dev build` 0 warnings (TWA0039 to TWA0043 clean); existing Role tests pass unedited; the
generated Role files are checked in as a golden that the fast CI group diffs; a `RolesModel.Definition()`
test passes; the published server has no Ramani assembly; `dev template-smoke --matrix` is green.
If a check fails, Role stays hand-written and the card names the model fact that failed.

## Checklist

- [ ] Role model and split
- [ ] Every proof check
- [ ] Skill and Design-region edits

## Session

- Created: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-09), task 580 fold-in

## Depends on

- 585
