# Round 3 — general
**Date:** 2026-12-18
**Scope reviewed:** 64a6d9d7b..88a8dffcb (M2 fix delta: aa7ba6ded, fdca053d1, b553724cd, 6f9b13df9, ccc9f729a, 88a8dffcb). Also read the 636-007 card as published on master (87dea7f22, same as origin/master).

## Summary

The delta changes only kanban files. No source, test, skill, or doc file changed. The
implementer wrote the proposed 636-007 card into `work.md`, because the card is held by a
separate claim (session 893309). The launcher published that spec to master
(ee90bcfda, landed in 87dea7f22) and wrote a resume note in `task.md` saying M2 needs no more
change on this branch. The published card has the description, Depends on 636-003, the
requirements, the checklist, and the AgentHumanLink Design-region rewrite that M2 asked for.
M2 is fixed. One small gap remains: the card has no `## Parent` heading. M2 asked for one, and
every other 636 child card has one.

## Issues

### Issue 1 — Severity: nit
- File: kanban (master) to-do/636-007-add-a-read-only-attribute-facet-to-emit-get-only-domain-properties-for-agent-human-link/task.md:1
- Description: The published 636-007 card has no `## Parent` / `636` section. The 636-003
  proposal in `work.md` had one, and so do 636-001, 636-002, 636-003, 636-004, 636-005 and
  636-006. The launcher's published version dropped it. The child id still encodes the parent,
  so a reader can tell where it belongs, but the card does not match its siblings.
- Suggestion: Add `## Parent` / `636` to the 636-007 card through its own claim (session 893309)
  the next time that card is edited. This branch cannot do it because the card is not on it.
- Status: open

## Prior findings re-verified

- M1 (suggestion): stays fixed. No source changed in this delta.
- M2 (suggestion): fixed. `git diff --exit-code ee90bcfda 87dea7f22 -- 'kanban/to-do/636-007*'`
  and `git diff --exit-code 87dea7f22 origin/master -- 'kanban/to-do/636-007*'` are both clean, so
  master has the spec the launcher wrote. The card has the description, `## Depends on` 636-003,
  the opt-in get-only facet, the three marked creation values, private setters kept on unmarked
  attributes, the AgentHumanLink Design-region rewrite, construction and EF reload checks, the
  pending-model check, and golden regeneration. That is everything M2 asked for except the Parent
  heading (Issue 1).

## Goal restatement check

`## Goal (implementer restatement)` matches `task.md` and adds the M1 and M2 fix-pass scopes.
I found no misread.

## Recorded gates

`work.md` "M2 fix pass" and "M2 verification after resume" record `./bin/dev build` (0 warnings,
0 errors) and `ganda repo audit --fix` (47 checks, 0 failures). The delta changes only kanban
markdown, so no test needs to run again. That record covers the delta. I ran no gates. The only
commands I ran were read-only git commands (`log`, `show`, `diff`, `ls-tree`) and `grep`.
