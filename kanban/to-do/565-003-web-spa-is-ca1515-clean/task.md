# web-spa is CA1515-clean

## Description

### Summary
Sort web-spa's 539 reports and remove its project opt-out.

### Why
Steven 2026-12-02: "if a class has no consumer shouldn't it be internal?" A type marked
`public` should mean another assembly or a framework uses it. CA1515 ("consider making
public types internal") is on at the root and silenced for whole trees. Task 563 (done)
measured it with the opt-outs lifted: 1,438 reports. Its per-project table is in
`kanban/done/563-types-with-no-outside-caller-are-internal-narrow-the-ca1515-opt-outs/task.md`.
CA1515 applies to applications only, so every class library reports 0. 36 of the reports are on `.razor.cs` files. A Blazor component's partial class has
to be public, so those stay. The other 503 have not been sorted.

### What
- Keep the component partials public with one narrow opt-out that names Blazor components as
  the reason. Check whether `.razor` files with no code-behind also report, and cover them
  the same way.
- Sort the other 503: used by another assembly (the SPA integration tests, web-server for
  server render), required public by a named mechanism (TimeWarp.State actions and handlers,
  mediator, JSON source generation, JS interop, dependency injection of a public service into
  a public component), or neither. Put the counts per bucket and the mechanisms found in the
  task notes.
- A public component's public or protected members cannot expose an internal type. Where
  making a type internal breaks that, the type stays public and that is its mechanism.
- Make the "neither" types internal.
- Remove the web-spa CA1515 opt-out 565-001 added.
- If one mechanism accounts for most of the 503 and has no narrow opt-out shape, stop after
  the sort, record it, and propose the opt-out shape in the notes.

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

- [ ] Counts per bucket and the mechanisms are in the notes
- [ ] web-spa reports no CA1515 with no project-wide opt-out
- [ ] `dev build` 0 warnings; `dev template-smoke` passes
- [ ] The SPA still runs: the web integration tests pass

## Depends on

- 565-001

## Session

- Created: b4084b5f-e70f-48de-a646-6fb19da165f7 (2026-12-03)
