# Add a read-only attribute facet to emit get-only domain properties for AgentHumanLink

## Description

AgentHumanLink assigns AgentPrincipalId, HumanPrincipalId and CreatedAt only at construction. The domain generator emits private setters for all three, so the partial can still reassign them. Express the constraint in the Ramani model and enforce it at compile time.

## Depends on

- 636-003

## Requirements

- Add an opt-in read-only attribute facet to the domain profile. Emit `{ get; }` for marked attributes and preserve private setters for unmarked attributes.
- Mark AgentPrincipalId, HumanPrincipalId and CreatedAt in AgentHumanLinksModel. Preserve constructor assignment, EF materialization and the existing schema.
- Update the AgentHumanLink Design region when the properties become get-only. Replace the missing-facet explanation with the constructor assignment rule.

## Checklist

- [ ] Test generation for marked and unmarked attributes.
- [ ] Mark the three creation values and update the Design region.
- [ ] Verify all three values after construction and after saving and reloading through a fresh EF context.
- [ ] Check for pending EF model changes and expect none.
- [ ] Run `./bin/dev regenerate-generated` and commit the updated golden.

## Session

- Created: 893309 (2026-12-18), by the 636-003 walk (review round 2 M1); the walk could not write this spec into the card because the claim was held by its own child session.
- Spec written: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-18), from the proposed card in 636-003 `work.md` (review round 2 M2).
