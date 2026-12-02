# Types with no outside caller are internal: narrow the CA1515 opt-outs

## Description

### Summary

CA1515 ("consider making public types internal") is on at the root and silenced for whole
trees. Measure which public types need to be public, make the rest internal, and narrow each
opt-out to the cases that need it.

### Why

Steven 2026-12-02: "if a class has no consumer shouldn't it be internal?" A type marked
`public` should mean another assembly or a framework uses it.

### Current opt-outs

- `source/container-apps/Directory.Build.props`: `NoWarn` CA1515, reason "Public types in the
  SPA/host — template surface, not a single-file app".
- `tests/Directory.Build.props`: `NoWarn` CA1515, reason "must be public for test discovery".
- `tools/dev-cli/Directory.Build.props`: CA1515 in a long `NoWarn` list with no reason of its
  own.
- Three single suppressions recorded in `.timewarp/suppression-baseline.json`.

### What

- **Measure first.** With the opt-outs lifted locally, count CA1515 reports per project and
  sort each into: used by another assembly in the solution; required public by a framework
  (name the framework and the mechanism: Razor components, FastEndpoints discovery, EF Core,
  mediator handlers, Jaribu discovery, source-generated partials); neither. Put the table in
  the task notes before changing code.
- Make the "neither" types internal.
- Replace each tree-wide `NoWarn` with the narrowest form that covers what the table shows is
  needed, and give each a one-line reason that names the mechanism. Where a whole project
  must stay public, say why.
- Check the tests claim. If Jaribu discovers internal test classes, drop that opt-out.
- If the count is too large for one change, stop after the measurement, record the table,
  and propose the split in the notes.

## Checklist

- [ ] The per-project table is in the notes
- [ ] Types with no outside caller are internal
- [ ] Each remaining opt-out is the narrowest that works and names its mechanism
- [ ] `dev build` 0 warnings; `dev template-smoke` passes

## Session

- Created: b4084b5f-e70f-48de-a646-6fb19da165f7 (2026-12-02)
