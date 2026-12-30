# Work

## Goal (implementer restatement)

Define how Architecture generates domain operations and EF mappings from the UML domain model.

- Use Tenant owning Orders, Order composing Lines and Order referencing Customer as the smallest example.
- Give Customer its own path to the application.
- Keep all changes in Architecture.
- Document the Ramani contract and validate the design against a Financial example without editing either repository.
- The settled matrix stays fixed. Composition is exclusive lifetime ownership with cascade and no reparent. Aggregation is organizational ownership with Restrict, and owner deletion waits for explicit child deletion or atomic reassignment. A plain association has no ownership and uses NoAction. A typed id without a line infers neither ownership nor an FK policy.
- Resolve Q1–Q7 in rfc/rfc.md. Record evidence, reviewer tally, dissent and decision rationale.
- Specify valid and rejected models with expected diagnostics for missing or ambiguous owners, reversed roles, self-links, multi-hop cycles and unreachable roots. Cover data-dependent cycles during concurrent moves.
- Show generated domain APIs, EF configuration and PostgreSQL DDL for each matrix row. Identify the source of each effective policy and reject incompatible overrides.
- Define tests for tracked loaded and unloaded graphs, ExecuteDelete and direct SQL. Assert actual surviving rows, FK values and rollback on failure. Check parent deletion, child removal, reverse deletion, forbidden reparenting, atomic moves and failed moves. Distinguish physical deletion from status changes.
- Compare Restrict and NoAction on ordinary PostgreSQL FKs where outcomes often coincide. Inspect emitted constraints as well as results. Exercise optional tracked FKs that EF may null before deletion and verify ownership cannot be lost.
- Plan migration checks for existing orphans, cycles and conflicting mappings, safe backfill and rollback. Validate the example against Financial and show Explorer ancestry, effective policy and origin.
- Fold accepted changes into authoritative code, tests and guidance on this task. For each explicit deferral record scope, reason and revisit condition. Record verification in work.md.

## Session

- Round 3 review, Codex general, effort 1. The record helper checked the task and validation notes read-only. The host records session identifiers.

- Round 2 review, Codex general, effort 3, uncapped. Trace assisted with read-only EF mapping and test inspection. The host records session identifiers.

- Round 1 review, Codex general, effort 3, with read-only persistence tracing by trace. The host records the session identifiers.

- Implementer: Grok rfc oracle (2026-12-30)
- Implement-fix-2: Grok (2026-12-31). M1–M5.
- Implement-fix-3: Grok (2026-12-31). M6. The owner trigger is installed after the tables exist. Flow and this repo had no earlier statement of that step.
- Review oracle: review by reviewer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 200), artifacts verdict.json — 2026-12-30T17:26:37Z
- Implement oracle: implement-fix-2 by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a2c7fd-5ff0-7902-81a2-58e868ca35ec, max-turns 500, Done — 2026-12-30T18:55:48Z
- Implement oracle: implement-fix-3 by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a2c851-4c7e-7893-89ac-17785c2201b3, max-turns 500, Done — 2026-12-30T19:10:09Z

## Review

- Round 1: Changes requested — M1, M2, M3, M4, M5. Fixed on the implement-fix-2 pass.
- Round 2: Blocked — open M6. Fixed on the implement-fix-3 pass.
- Round 3: Done
## Notes

- Working RFC: `rfc/rfc.md`. Ballots are sidecars under `rfc/` and are copied into the Reviewer opinions section without rewriting them.
- Ramani and Financial are evidence only. This walk does not edit those repositories.

## Checklist additions

- Entity composition, including a `BEFORE UPDATE` trigger on the owner column and a version walk that sees a composition foreign key that is not EF-owned. Scope: the generator reports TWE022 and emits nothing for an entity part. Reason: a private setter does not bind SQL, and the version walk does not yet see that foreign key. Value-object composition stays `OwnsMany`. A strict model emits a `BEFORE UPDATE` trigger that rejects a change to the owner column after `{Model}OwnershipGuards.Apply` or the migration that runs its `Sql`. Direct SQL that reparents the part then fails, and the row keeps its owner. A non-strict model does not emit the trigger, and that first-cut limit remains until the model opts in. Revisit when a product model composes an entity.
- Recursive same-type ownership and the retryable lock. Scope: same-type ownership is TWE022. Reason: the written lock can commit a cycle or deadlock. A non-recursive required foreign key whose owner type is not the part type cannot cycle. Revisit when a product model needs a tree and the protocol is: collect ids, `SELECT … FOR UPDATE` in id order, re-read, retry if a new id appears, then assign, inside the save transaction.
- Repo Explorer panel. Scope: the generator emits an internal `{Model}Ownership` document with the parent edge and the root edge. Reason: timewarp-dev-tools is another repository, and this cut adds no public host type. Revisit when that host reads the document.
- Feedback attachment cascade and `OwnerPrincipalId`. Scope: inventory only. The attachment cascade stays the hand-written optional foreign key, and `OwnerPrincipalId` stays a scalar with no foreign key. Reason: separate class models cannot state an association (CM009). Revisit when the feedback model can state that association.
- Legacy implicit roots. Scope: a model with only value-object compositions stays the first cut and is not stamped «ApplicationRoot». Reason: opt-in would otherwise cliff every current model. Revisit when that model opts in.
- A dev command that rewrites a live schema. Scope: the plan is one later migration under a table lock that repeats the backfill and checks nulls, missing targets, and cycles before `NOT NULL` and the foreign key. Reason: no current model opts in, so this cut adds no owner column. Revisit when a model opts in and existing rows need that backfill.
- Editing timewarp-financial or timewarp-ramani. Scope: neither repository changes. Financial is inventory in the skill and the resolution. Revisit only if a later task is filed in that repository.

## Results

A both-ends-single association emits `WithOne`, so PostgreSQL unique-indexes that foreign key. A second non-null self-reference inserted with SQL is rejected, and several null references stay allowed. A strict value-object composition emits a `BEFORE UPDATE` trigger that rejects a change to the owner column once it is installed, and the row keeps its owner. `EnsureCreated` and an EF migration scaffold leave that trigger absent. After the owned tables exist and before writes, tests call `{Model}OwnershipGuards.Apply(context.Database)`, and a product migration runs `migrationBuilder.Sql({Model}OwnershipGuards.Sql)`. Entity composition stays TWE022. The PostgreSQL suite applies the generated teaching configuration, typed ids, and cardinality. An unloaded tracked `Remove` and `ExecuteDelete` are separate cases, and both leave the principal, the dependent, and the owned line in place. Optional `NoAction`, `ClientSetNull`, and `ClientNoAction` stay on hand-written comparison fixtures.

### Review disposition

Round 3 (general, effort 1) closed the review as clean. Across three rounds, five bugs (M1–M5) and one suggestion (M6) are fixed, with no open findings or accepted exceptions. The installation guidance matches the generated guard and the PostgreSQL fixture. The review checked recorded validation without rerunning gates. See the [framework](review/review-framework.md), [merged review](review/round-3/merged.md) and [verdict](review/round-3/verdict.json).

Round 2 (general, effort 3) requested changes. Five bugs fixed (M1–M5) and one suggestion (M6) fixed on this pass. The shipped guidance now says to call `{Model}OwnershipGuards.Apply(context.Database)` after table creation and before writes, and to install the same `Sql` from the migration that creates the owned table. The before-and-after trigger assertions in `Script_Should_EmitRestrictAndOmitNoAction` were left in place. See the [framework](review/review-framework.md), [round 2 review](review/round-2/merged.md) and [verdict](review/round-2/verdict.json).

Round 1 (general, effort 3) requested M1–M5. This pass fixes them. See [framework](review/review-framework.md), [merged review](review/round-1/merged.md) and [verdict](review/round-1/verdict.json).

### How to validate

Smoke: build the repo and lint skills at the pinned vally. Read the owner-trigger install in `skills/tw-aggregate-pattern/references/ownership-and-deletion.md`.

Expect: build is 0 warnings and 0 errors. Skill lint is 17/17. The reference names `{Model}OwnershipGuards.Apply(context.Database)` after the tables exist and before writes, and `migrationBuilder.Sql({Model}OwnershipGuards.Sql)` in the migration `Up` after `CreateTable`. `Script_Should_EmitRestrictAndOmitNoAction` still asserts `Line_owner_immutable` is absent after `EnsureCreated` and present after `OrdersOwnershipGuards.Apply`. This pass edited no test file and no production C#, so those Jaribu classes were not re-run. They are csproj classes (`RegisterTests`), not standalone runfiles. CI runs the full suite.

Implement-fix-3, this tree:

- `./bin/dev build` — PASS, 0 errors, 0 warnings, 232.8s. Log: `artifacts/dev-logs/build.log`. Each logged build reports 0 Warning(s) and 0 Error(s).
- No test file was added or edited. `domain-model-ownership-tests.cs` and `ownership-delete-behavior-tests.cs` were not re-run. Their results on the prior tree are below.
- `mise exec node@26.15.0 -- ./bin/dev lint-skills` — PASS. vally 0.19.0, 17 skills linted, 17 passed, both eval specs valid. The active node 26.15.1 does not provide vally.
- `ganda repo audit --fix` — pass, exit 0, 50 passed, 0 failed, 4 warnings (build-settings, gitignore-scope, workflow-settings, written-paths: 42 unmatched paths). `--fix` did not change files.

Prior tree (implement-fix-2). The test files and the template output were not edited after these runs:

- `./bin/dev build` — PASS, 0 errors, 0 warnings, 279.3s. Log: `artifacts/dev-logs/build-fix-2b.log`.
- `./bin/dev test tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-ownership-tests.cs` — PASS. Class `DomainModelOwnership_Given_StrictModel`, 10.1s (command 20.5s). Log: `artifacts/dev-logs/test-fix-2-unit.log`. The model files that class reads were not edited after that pass.
- `./bin/dev test tests/container-apps/web/web-infrastructure-tests/ownership-delete-behavior-tests.cs` — PASS. Class `Ownership_Delete_Behavior_.Restrict_And_NoAction`, 24.3s (command 40.1s). Log: `artifacts/dev-logs/test-fix-2b-postgres.log`.
- `tests/architecture/architecture-conformance-tests/architecture-conformance-tests.cs` — passed on the tree that added the OwnershipTeaching package edges. Project references were not changed after that pass. That command's log was overwritten by later test runs.
- `mise exec node@26.15.0 -- ./bin/dev lint-skills` — PASS. vally 0.19.0, 17 skills linted, 17 passed. Log: `artifacts/dev-logs/lint-skills-fix-2.log`. The active node 26.15.1 does not provide vally.
- `./bin/dev template-smoke` — SUCCEEDED. SmokeDefault Release build 0 warnings, 0 errors, and `ownership-teaching` compiled in the generated app. Log: `artifacts/dev-logs/template-smoke-fix-2b.log`. The first run failed on the literal `TimeWarp.Architecture.Attributes` in `global-usings.cs`. The composed MSBuild `Using` fixed it.
- `ganda repo audit --fix` — pass, exit 0, 50 passed, 0 failed, 4 warnings (build-settings, gitignore-scope, workflow-settings, written-paths: 42 unmatched paths). Log: `artifacts/dev-logs/audit-fix-2b.log`. `--fix` did not change files.

### Evidence boundaries

- The generator tests compile the emitted C# and assert its text. They do not open PostgreSQL.
- The PostgreSQL tests apply the generated teaching configuration, typed ids, and relationship cardinality. They assert the create script, `pg_get_constraintdef`, the unique self-reference index (a second non-null reference inserted with SQL is `23505`; several nulls remain), the owner-immutability trigger (absent after `EnsureCreated`, present after `OrdersOwnershipGuards.Apply`; direct SQL that then changes the owner column fails and the row keeps its owner), the exception type, surviving rows, foreign-key values, and rollback. Optional `NoAction`, `ClientSetNull`, and `ClientNoAction` stay on hand-written comparison fixtures. The before-and-after assertions were not edited on this pass.
- Entity-composition reparent is not executed. That shape is TWE022.
- A lone aggregate with no strict edge is not a missing-owner diagnostic. The missing-owner case opts in with «ApplicationRoot» on another aggregate.
- timewarp-financial and timewarp-ramani were not edited. The Explorer panel is not in this repository.
- Goldens for the non-strict widget models matched. `TIMEWARP_UPDATE_GOLDENS` was not set. No page or UI file changed, so there is no screenshot.

## Refactor proposal

None.

## Spec corrections

Original, `rfc/rfc.md` specification: "Direct SQL can still `UPDATE` an entity line's `"OrderId"`. The generator does not emit a trigger in this cut. The domain guarantee is the private setter and the absence of a move operation. Tests record that bypass rather than pretending the database forbids it."

Change, recorded in the resolution (the matrix in `task.md` is unchanged): entity composition stays TWE022 and still emits no trigger. Value-object composition stays `OwnsMany` with the owner id in the key. A strict model emits a `BEFORE UPDATE` trigger that rejects a change to that column. Direct SQL that reparents the part fails, and the row keeps its owner. A non-strict model does not emit the trigger, and that first-cut limit remains until the model opts in.
