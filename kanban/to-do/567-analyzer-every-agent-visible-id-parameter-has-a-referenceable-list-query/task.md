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

- [ ] Confirm how typed ids and agent visibility are discoverable at compile time
- [ ] Analyzer + tests (positive, negative, handler-stamped exemption)
- [ ] Fix or add `[ReferenceableResource]` for current violations, or list them in Results

## Notes

Follow-up from task 490 (Related follow-ups) and the vercel-labs/ui comparison, 2026-11-14.

## Results
