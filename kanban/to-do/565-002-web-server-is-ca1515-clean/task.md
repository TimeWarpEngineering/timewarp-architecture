# web-server is CA1515-clean

## Description

### Summary
Sort web-server's 54 reports and remove its project opt-out.

### Why
Steven 2026-12-02: "if a class has no consumer shouldn't it be internal?" A type marked
`public` should mean another assembly or a framework uses it. CA1515 ("consider making
public types internal") is on at the root and silenced for whole trees. Task 563 (done)
measured it with the opt-outs lifted: 1,438 reports. Its per-project table is in
`kanban/done/563-types-with-no-outside-caller-are-internal-narrow-the-ca1515-opt-outs/task.md`.
CA1515 applies to applications only, so every class library reports 0. web-server is referenced by `timewarp-testing`, the web integration tests and the
Playwright tests, so some of these types do have an outside caller.

### What
- Sort each reported type: used by one of the referencing test assemblies, required public by
  a framework (name the mechanism), or neither. Put the sorted list in the task notes.
- Make the "neither" types internal.
- Remove the web-server CA1515 opt-out 565-001 added. Add a narrow one only for a group that must
  stay public for one mechanism.

### Rules every child follows
- A type stays public only when another assembly in the solution uses it, or a framework
  requires it. Name the framework and the mechanism.
- Do not add `InternalsVisibleTo` to make a type internal. A type another assembly uses stays
  public.
- Where a group of types must stay public for one mechanism, use the narrowest opt-out that
  covers the group (for example an `.editorconfig` path section) with a one-line reason, not
  one suppression per type.
- CA1515 has a code fix. Use fix-all where it applies, then repair what breaks.
- Gates: `dev build` 0 warnings; `dev template-smoke` when template output changes.

## Checklist

- [ ] The sorted list is in the notes
- [ ] web-server reports no CA1515 with no project-wide opt-out
- [ ] `dev build` 0 warnings; `dev template-smoke` passes

## Depends on

- 565-001

## Session

- Created: b4084b5f-e70f-48de-a646-6fb19da165f7 (2026-12-03)
