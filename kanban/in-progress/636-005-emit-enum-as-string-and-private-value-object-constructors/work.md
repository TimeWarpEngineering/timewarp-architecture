## Goal (implementer restatement)

Emit enum-as-string and private value-object constructors

- G4. An enum attribute stored as a string, with a max length. The consumer shape is the feedback status, severity, and activity-kind columns.
- G5. An owned value object that:
  - uses a subset of its attributes as the key (FeedbackActivity's key is the owner id plus `Sequence`, not every attribute)
  - has optional attributes
  - has derived members the generator declares and does not write a body for
  - has a private constructor. The emitter must not write a public one. Internal factories stay hand-written on the partial.
- A model that uses these compiles. Keep the two kinds of gap apart (`skills/tw-aggregate-pattern`, "Refused vs. not expressible"):
  - The reader's TWE021 for an optional or derived «ValueObject» attribute is what G5 lifts. Reader errors this task does not lift stay TWE021, among them a single-valued owned part (OwnsOne).
  - Enum storage, a subset key, and constructor visibility have no profile tag today, so a model that omits them compiles clean and the emitter writes EF's enum default, an every-attribute key, and a public constructor. The tests prove G4 and G5 by asserting the generated configuration and constructor, not by a clean build.
  - Still not expressible after this task, with no diagnostic: generated EF configuration for a non-root «Entity», copy-on-get `byte[]`, shadow properties, and check constraints. Do not claim they are TWE021.
  - Indexes, column defaults, and a jsonb string list are 636-002; do not remove them if that task has merged, and do not re-implement them here.
- Tests live with the analyzers (Jaribu). One test compiles a value object and asserts the generated constructor is private. One test asserts enum-as-string and the max length on the configuration. One asserts the generated owned key is the subset the model names. One asserts a reader error this task does not lift is still TWE021.
- Update "Refused vs. not expressible" in `skills/tw-aggregate-pattern`: take enum storage, the subset value-object key, and constructor visibility out of *Not expressible*, and take the optional or derived «ValueObject» attribute out of *Refused*. Check both lists against this task's generated-output and TWE021 tests, so each facet sits in exactly one place. Run `dev lint-skills`. Run `dev regenerate-generated` when a golden changes.



- Profile stereotypes and emitter support for G4 and G5, including a private constructor
- Analyzer test that the generated value-object constructor is private
- TWE021 still refuses the reader errors this task does not lift; generated mapping and key asserted
- Skill section "Refused vs. not expressible" updated; `dev lint-skills`

- M1. Test an unmarked value object holding a required, an optional, and a derived attribute. Assert HasKey, Property and Ignore.
- M2. Update both emitter Design regions and reorder the Column description.

## Session

- 2026-12-18 Implementing G4 and G5 in the claimed worktree.

The first build reported TWA0038 when the existing test file exceeded 500 lines. The activity example now lives in its own file. FeedbackItem and FeedbackActivity remain unchanged for 636-006.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-18T07:05:12Z
- Review oracle round 1: general reviewer (claude, model claude-opus-5-5), effort 2, turn cap 120, session not reported. Opened M1 (suggestion) and M2 (nit), both open; fix pass needed — 2026-12-18
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 801dc047-c076-4b87-a9b0-40a4f888ae0a, max-turns 120, artifacts general.md, merged.md — 2026-12-18T07:08:02Z

- 2026-12-18 Fix pass 2 addressed M1 with a compiled unmarked key example and M2 with updated emitter and profile Design regions.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-18T07:14:13Z
- Review oracle round 2: general reviewer (claude, model claude-opus-5-5), effort 2, turn cap 120. Reviewed aab9483aa..73ecbf918 and confirmed M1 and M2 fixed, with no new findings. Disposition: clean — 2026-12-18

## Results

The domain profile now supports storing enums as strings with a length limit and selecting an owned record’s key columns. A private constructor lets hand-written factories control creation. Optional values can be null, and derived properties get partial declarations and stay out of the constructor and EF mapping. Existing models keep their generated output.

### How to validate

Smoke — run the following commands from the task worktree. Both test files are project tests without a standalone JARIBU_MULTI guard. The CLI ran them together by class.

- `./bin/dev build` passed with zero warnings and errors.
- `./bin/dev test tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-source-generator-tests.cs tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-owned-activity-tests.cs` passed all four classes.
- `tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-source-generator-tests.cs` passed the existing output and TWE021 cases including OwnsOne, plus invalid enum storage and optional key checks.
- `tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-owned-activity-tests.cs` compiled the generated record, factory and configuration and verified the private constructor, partial getter, owner plus Sequence key, conversion and length.
- `./bin/dev lint-skills` passed all 17 skills and the eval specs.
- `./bin/dev regenerate-generated` passed with no golden changes.
- `./bin/dev check-version` passed.
- `./bin/dev template-smoke` passed the default variant.
- `ganda repo audit --fix` passed all 47 checks with zero warnings.

Expect — the generated ProbeTag constructor is private and accepts nullable previous status and note. The EF key contains ProbeId and Sequence only. Status and Previous use string conversion and a 32-character limit. A single-valued owned part still reports TWE021.

### Fix pass 2

Smoke — repeat the build, the changed project test file and the audit in order.

- `./bin/dev build` passed with zero warnings and errors.
- `./bin/dev test tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-owned-activity-tests.cs` passed the owned activity class through the project runner.
- `ganda repo audit --fix` passed with 46 checks passed, zero failures and one kanban-landed warning for the separate live walk on 636-003.

Expect — with no Key marks, HasKey contains only ProbeId and Sequence, Property maps the nullable Note without facets, and Ignore excludes the derived Summary.

### Review disposition

Two rounds were run at effort 2 with the general reviewer (claude-opus-5-5). Final counts: bug 0; suggestion 1 fixed (M1); nit 1 fixed (M2); 0 open; 0 wontfix. The disposition is **clean**. Paths: `review/review-framework.md`, `review/round-2/merged.md`, `review/disposition.md`.

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
