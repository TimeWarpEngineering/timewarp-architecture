# Round 1 — merged findings
**Date:** 2026-12-18
**Sources:** general
**Scope reviewed:** c0caf0388..043b8224a

## Summary

The Ramani port of AgentHumanLink reproduces the hand-written mapping (filtered unique index, both
defaults, jsonb converter and comparer, Version access mode) and leaves the behavior unchanged. The
recorded Results and How to validate cover the pending-model check and each facet that check does
not prove. One open suggestion: three properties lost compile-time immutability, and the Design
region does not name the missing facet.

## Evidence

No screenshots were listed under evidence/ for this round. None were viewed.

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: suggestion — Status: open
- File: source/container-apps/web/features/agent-links/agent-human-link-domain.cs:9
- Description: `AgentPrincipalId`, `HumanPrincipalId` and `CreatedAt` were get-only before the
  port. The domain emitter now writes them with private setters
  (`domain-model-emitter.cs:142`; golden `agent-human-link.g.cs`). The Design rule "The principal ids
  stay fixed after creation" now depends on discipline. `tw-aggregate-pattern` says to name a facet
  the profile cannot express in the type's Design region, and that is not done.
- Suggestion: Add a Design region line saying the profile has no read-only facet, the generated
  setters are private, and the partial never assigns these three properties. File a follow-up task
  under 636 for a read-only attribute facet that makes the domain emitter write `{ get; }`.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- None (single reviewer).
