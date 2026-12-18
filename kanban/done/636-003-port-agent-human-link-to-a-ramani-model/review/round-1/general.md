# Round 1 — general
**Date:** 2026-12-18
**Scope reviewed:** c0caf0388..043b8224a (branch `task/636-003-port-agent-human-link-to-a-ramani-model` vs merge base on `master`)
**Rubric:** `tw-review-standards` Evidence policy and Review rubric

## Summary

The change moves AgentHumanLink's structure and EF mapping onto `AgentHumanLinksModel`
(holder shape matches `RolesModel`: internal, slice namespace, `RecordEmission.Off`,
`DomainProfile`, «AggregateRoot»). The generated mapping keeps the filtered unique index (through
`FilterMember: "OpenLinkIndexFilter"`), the `false` and `'[]'::jsonb` defaults, the jsonb converter
and comparer, and the `Version` property access mode. The goldens under
`goldens/domain-model/agent-human-links/` match that. `Create`, Approve, Deny, Revoke, the grant
mutations and `Invariants` are unchanged line for line. The recorded `## Results` cover
`has-pending-model-changes` (clean), model checks for both defaults, the jsonb column type and
converter, the filter and the concurrency token, and a live PostgreSQL round trip of the
permission-id list. Risk is low. One finding: the port drops compiler-enforced immutability for three
properties, and the Design region still states that rule without naming the facet the profile
cannot express.

The implementer restatement matches `task.md` (copied verbatim, minus the Propagation line). No
misread.

## Issues

### Issue 1 — Severity: suggestion
- File: source/container-apps/web/features/agent-links/agent-human-link-domain.cs:9
- Description: Opportunity (types over discipline). Before the port, `AgentPrincipalId`,
  `HumanPrincipalId` and `CreatedAt` were get-only (`{ get; }`), so the compiler kept them fixed
  after `Create`. The domain emitter writes every stored attribute as `{ get; private set; }`
  (`source/analyzers/timewarp-architecture-analyzers/generators/domain-model-emitter.cs:142`), and
  the profile has no read-only facet. In `goldens/domain-model/agent-human-links/agent-human-link.g.cs`
  all three properties now have private setters. Trigger: any later edit to the behavior partial that assigns
  `AgentPrincipalId = …` now compiles. Impact: the Design line "The principal ids stay fixed after
  creation" depends on discipline, and nothing enforces it. Neither Invariants nor a test catches a
  reassignment to another valid, distinct id. `tw-aggregate-pattern` ("Which types are modelled")
  says to name a facet the profile cannot express yet in the type's Design region. The implementer
  recorded the trade-off only in `work.md` `## Session`, which is not an intent source in the code.
- Suggestion: In the Design region, say that the generated partial gives these three properties
  private setters because the profile has no read-only facet, so the partial must never assign
  them. File a follow-up task under 636 for a read-only attribute facet (UML `isReadOnly`) that
  makes the domain emitter write `{ get; }`. EF already binds those values through the
  constructor. Recurrence: that emitter facet. A Design note alone does not stop a repeat.
- Status: open
