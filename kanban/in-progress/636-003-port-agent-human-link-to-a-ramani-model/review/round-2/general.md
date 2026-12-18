# Round 2 — general
**Date:** 2026-12-18
**Scope reviewed:** 043b8224a..64a6d9d7b (fix delta: d8f282fa5 Design region and work.md; 64a6d9d7b kitchen land). Also read the follow-up card 636-007 on master (497242da2, landed in 97be37daf).

## Summary

The fix pass for M1 rewrites the AgentHumanLink Design region. It now says the profile has no
read-only facet, so AgentPrincipalId, HumanPrincipalId and CreatedAt get private setters, and the
partial passes them to the constructor and never reassigns them. I checked that claim against the
partial: `Create` passes all three to the constructor, and Approve, Deny, Revoke and the grant
mutations assign none of them. The comment sits in the Design region and has no task number or
dating (TWA0053, TWA0054). M1 is fixed. The second half of M1 was a follow-up task. The task was
created as 636-007, but its `task.md` on master is still the empty create template. The scope is
written only in this task's `work.md`, so the follow-up is not usable from its own card.

## Issues

### Issue 1 — Severity: suggestion
- File: kanban (master) …/636-007-add-a-read-only-attribute-facet-to-emit-get-only-domain-properties-for-agent-human-link/task.md:1
- Description: 636-007 was created in 497242da2 and landed in 97be37daf, and its body is still
  template text: `[Brief description of the task]`, `Item 1`, `Item 2`, `[Additional context]`.
  It has no `## Parent` line, even though `work.md` says it was filed under 636. The scope
  appears only in 636-003's `work.md` under "M1 fix pass": add a read-only facet to the domain
  profile, emit `{ get; }` for marked properties, mark these three properties, check constructor
  assignment and EF materialization, regenerate the golden, and keep private setters on unmarked
  properties. A walk launched on 636-007 would start with no spec. Nothing on that card says
  the new AgentHumanLink Design sentence ("The profile has no read-only facet…") must be
  rewritten when the facet lands.
- Suggestion: Write 636-007's spec on its card: `## Parent` 636, the description, the
  requirements and the checklist from the M1 fix-pass note. Add a requirement to update the
  AgentHumanLink Design region when the three properties become get-only. Then land the card
  the way 636-007 was created.
- Status: open

## Prior findings re-verified

- M1 (suggestion): fixed. `agent-human-link-domain.cs:9-11` names the missing facet, the private
  setters and the no-reassignment rule. `rg -n "(AgentPrincipalId|HumanPrincipalId|CreatedAt)\s*="`
  over `features/agent-links/` finds no assignment to these properties on the aggregate. The
  matches are contract and command types. The follow-up half of M1 moves to Issue 1 above.

## Recorded gates

`work.md` "M1 fix pass" records `./bin/dev build` (0 warnings, 0 errors) and `ganda repo audit --fix`
(46 checks, 0 failures). The only source change is a comment, so no test needs to run again. That
record covers the delta. I ran no gates. The only commands I ran were read-only: git and rg.
