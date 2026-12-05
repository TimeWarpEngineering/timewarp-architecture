# Analyzer: every agent-visible ID parameter has a referenceable list query

## Description

The Ask panel's `@` picker and the agent can only hand a tool an ID the user can look up.
Lookup comes from list queries marked `[ReferenceableResource(prefix, displayName, IdProperty=,
LabelProperty=)]` (task 345; registry in `features/application/agent/resource-reference-registry.cs`,
generator `source/analyzers/timewarp-architecture-analyzers/generators/resource-reference-registry-generator.cs`).
Only four types are referenceable today (principal, role, feedback, my-feedback). A command
whose parameter is a typed id with no referenceable list query leaves the agent guessing.

Add an analyzer diagnostic: for each catalog action with agent visibility (`Agent` or `Both`),
every parameter or command property whose type is a typed id (TypedId generator) must have a
`[ReferenceableResource]` list query whose `IdTypeName` matches. The message names the id type
and the fix (add the attribute to a list query, or mark the parameter as stamped by the handler
like `UserId`).

## Checklist

- [x] Confirm how typed ids and agent visibility are discoverable at compile time
- [x] Analyzer + tests (positive, negative, handler-stamped exemption)
- [x] Fix or add `[ReferenceableResource]` for current violations, or list them in Results

## Goal (implementer restatement)

An agent can only fill an id parameter when the user can look that id up with the `@` picker,
and the picker lists only `[ReferenceableResource]` list queries. Add a build-time warning so an
agent-visible catalog action cannot ask for a typed id nobody can look up.

Acceptance criteria:

- A new convention analyzer rule (next free id, TWA0055) inspects every `[CatalogAction]` Action
  whose `Visibility` includes `Agent` (`Agent` or `Both`).
- It reads the parameters the catalog exposes (the Action's first explicit constructor) and, for a
  complex parameter, its public properties one level down, the same shape `CatalogAgentSchema`
  gives the agent.
- Any of those whose type is a `[TypedId]` (also nullable, or a collection of one) needs a valid
  `[ReferenceableResource]` contract, in this compilation or a marked contracts assembly, whose
  `IdTypeName` is that type's name. Otherwise the rule warns and the message names the id type
  and both fixes.
- The handler-stamped exemption is an explicit marker: a new `[HandlerStamped(reason)]` attribute
  in the attributes package, on the parameter or property. A blank reason does not exempt.
- Tests: clean (matching list query), flagged (no list query), handler-stamped exemption, plus
  Human-only actions and Guid parameters stay clean.
- Current violations are fixed or listed under Results.

## Review

- Round 1: Done

## Notes

Follow-up from task 490 (Related follow-ups) and the vercel-labs/ui comparison, 2026-11-14.

## Results

New convention analyzer rule **TWA0055** (`AgentIdReferenceAnalyzer`, in
`source/analyzers/timewarp-architecture-convention-analyzers/agent-id-reference-analyzer.cs`). For every
TimeWarp.State `[CatalogAction]` whose `Visibility` has the Agent flag (`Agent` or `Both`), it reads the
Action's first explicit constructor (the catalog's parameter rule) and, for a complex parameter such as a
`Command`, its public instance properties one level down (the shape `CatalogAgentSchema` gives the agent).
Any member whose type is a `[TypedId]` struct, also `Nullable<T>`, an array or an `IEnumerable<T>` of one,
must match the `IdTypeName` of a `[ReferenceableResource]` contract that reads cleanly in this compilation
or a marked contracts assembly (the same set `ResourceReferenceRegistryGenerator` emits). Otherwise the
rule warns on the constructor parameter, naming the action, the member, the id type and both fixes. The
handler-stamped exemption is a new `[HandlerStamped(reason)]` attribute in the attributes package
(`handler-stamped-attribute.cs`), on the parameter or the property. A blank reason does not exempt.
`ReferenceableResourceShape.IsTypedId` is now public so the rule reuses the typed-id test. Release
tracking takes TWA0055 (next free TWA0056). The `tw-web-api-contracts` referenceable-resources reference
documents the rule.

Current violations: none. `./bin/dev build` is 0 warnings and 0 errors with the rule on. Today's
agent-visible actions take ids as `Guid` (`Credentials.RenameCredential` / `RevokeCredential` `credentialId`,
`Feedback.OpenFeedback` `feedbackItemId`, `Role.UpdateRole` `command.RoleId`), and the rule does not check
`Guid`, as the task scopes it to typed ids. Each of those three id kinds already has a referenceable list
(credential, feedback, role). A follow-up could move those parameters to typed ids so the rule covers them.

### How to validate

Smoke: `./bin/dev test tests/analyzers/timewarp-architecture-analyzers-tests/agent-id-reference-analyzer-tests.cs`.
Expect 13 passed: an agent-visible action taking `GadgetId` (no list query) warns TWA0055 with the
message arguments, including `command.GadgetId` through a command property and nullable/array forms;
`Both` warns; `WidgetId` (has a `[ReferenceableResource]` list, in this project or a marked referenced
contracts project) is clean; `Human` visibility, `Guid`, and `[HandlerStamped("…")]` on a parameter or a
property are clean; a blank reason and a misshapen list query still warn.

Gates run:

- `./bin/dev build` — passed, 0 warnings, 0 errors (no TWA0055 in the template).
- `./bin/dev test tests/analyzers/timewarp-architecture-analyzers-tests/agent-id-reference-analyzer-tests.cs`
  - `agent-id-reference-analyzer-tests.cs` — 13/13 passed (new file).
- `./bin/dev test tests/analyzers/timewarp-architecture-analyzers-tests/referenceable-resource-analyzer-tests.cs tests/analyzers/timewarp-architecture-sourcegenerator-tests/resource-reference-registry-generator-tests.cs` (these cover the edited shared `referenceable-resource-shape.cs`)
  - `referenceable-resource-analyzer-tests.cs` — 15/15 passed.
  - `resource-reference-registry-generator-tests.cs` — 3/3 passed.
- `./bin/dev lint-skills` — passed, 17 skills (skill reference edited).
- `./bin/dev deps check` — not run, no package reference changed.

### Review

Round 1, effort 2, roster general (grok). Counts: bug 0, suggestion 0, nit 0; open 0. Disposition: clean. No wontfix and no escalation. The implementer restatement matches the task; nothing recorded under Learnings. Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 914d8fef-9ce0-4062-8902-3240c59d86a7, max-turns 500, Done — 2026-12-05T15:19:26Z
- Review oracle: grok session d8d1da3f-a1ef-49a1-8a4b-536ea4159efa (2026-12-05), effort 2, roster general, turn cap 120 (cursor uncapped)
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session d8d1da3f-a1ef-49a1-8a4b-536ea4159efa, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-05T15:28:59Z
