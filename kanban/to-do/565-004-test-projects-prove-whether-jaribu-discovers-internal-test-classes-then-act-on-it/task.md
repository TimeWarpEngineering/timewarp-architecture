# Test projects: prove whether Jaribu discovers internal test classes, then act on it

## Description

### Summary
`tests/Directory.Build.props` silences CA1515 with the reason "must be public for test
discovery". Nobody has checked that. Check it, then either make test types internal or keep
the opt-out with a reason that is true.

### Why
Steven 2026-12-02: "if a class has no consumer shouldn't it be internal?" A type marked
`public` should mean another assembly or a framework uses it. CA1515 ("consider making
public types internal") is on at the root and silenced for whole trees. Task 563 (done)
measured it with the opt-outs lifted: 1,438 reports. Its per-project table is in
`kanban/done/563-types-with-no-outside-caller-are-internal-narrow-the-ca1515-opt-outs/task.md`.
CA1515 applies to applications only, so every class library reports 0. 827 of the 1,438 reports are test types.

### What
- **Prove it on one project.** Pick a small test project, make one test class internal, and
  run it. Record the command and the result in the task notes. Cover both shapes the repo
  uses: a test project, and a co-located `*-tests.cs` runfile (web-jaribu-tests,
  api-jaribu-tests).
- **If internal classes are discovered:** make the test types internal across `tests/` and
  the co-located runfiles with the CA1515 fix, and delete the opt-out from
  `tests/Directory.Build.props`. `timewarp-testing` is a library, is not in the warning set,
  and keeps its public test API.
- **If discovery requires public:** change no types. Keep one tests-tree opt-out and rewrite
  its reason to name Jaribu discovery and how it was checked. Do not change Jaribu from this
  task: record what Jaribu would need in the notes and stop there.
- If the two shapes differ, apply each answer to its own shape.
- The co-located runfile shape is silenced by the `.editorconfig` section `[source/container-apps/**/*-tests.cs]` (added by 565-001). This task removes that section or rewrites its reason, together with the `tests/Directory.Build.props` CA1515 line and the matching `.timewarp/suppression-baseline.json` counts.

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

- [ ] The discovery check, its command and its result are in the notes for both shapes
- [ ] Either test types are internal and the tests opt-out is gone, or the opt-out stays with a
      checked reason
- [ ] `dev build` 0 warnings; every affected test project still discovers and passes the same
      number of tests as before (counts in the notes)

## Session

- Created: b4084b5f-e70f-48de-a646-6fb19da165f7 (2026-12-03)
