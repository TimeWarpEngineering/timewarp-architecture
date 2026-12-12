# Round 2 — general
**Date:** 2026-12-12
**Scope reviewed:** fix delta `b3edb6f98` (fix(roles): emit or refuse every operation multiplicity) against round 1 M1 and M2, plus the updated `## Goal (implementer restatement)` and `## Results` in task.md.

## Summary

The fix pass makes `DomainClassReader.MapOperations` read every operation multiplicity. A parameter
of `1` or `0..1` is the bound type or `T?`. A many-valued parameter is `IEnumerable<T>`. A return of
`1` or `0..1` is the bound type or `T?`. A many-valued return, or any other parameter multiplicity,
adds a TWE021 that names the rule and drops the operation. This matches the attribute rule at
`domain-class-reader.cs:308-309` (`0..1` is optional, anything other than `1` is refused). Three new
generator tests cover a single-valued `Returns`, a `0..1` parameter and return (each compiled against
a hand-written body), and the many-valued return refusal. The Design regions in the reader, class
reader, model and emitter, and `tw-aggregate-pattern`, state the same rule. `dev template-smoke` is
now recorded (M2). No new defects found in the delta.

## Re-verification of round 1

- M1 (bug): fixed. `ReturnMultiplicity` is now read (`domain-class-reader.cs:215`). `0..1` emits `?`
  (`:245`), and every unsupported multiplicity reaches a TWE021 with the rule (`:205`, `:223`).
  Role's own multiplicities (`1` and `0..*`) go down the same paths as before. The recorded fix-pass
  build (0 warnings) compiles RolesModel through the generator, so Ramani's default parameter
  multiplicity is `1`, and the golden needs no regenerate.
- M2 (nit): fixed. `./bin/dev template-smoke` PASS is recorded under `## Results`, with the reason
  `--matrix` was not needed.

## Issues

None.

## Notes

- The parameter refusal branch (`:205`, a multiplicity such as `1..1`) has no test of its own. It
  uses the same `SingleValuedType` switch as the return path, whose refusal is tested, and it only
  differs in message text. Not raised.
- No targeted command was run. Every claim above comes from the diff and the recorded results.
- Restatement vs task: the fix-pass bullet in `## Goal (implementer restatement)` matches round 1
  M1's suggestion and the code. No misread.
